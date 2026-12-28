Imports System.Collections.Generic
Imports System.ComponentModel
Imports System.Diagnostics
Imports System.IO
Imports System.Linq
Imports System.Threading.Tasks

''' <summary>Makes a backup file and brings one back, with the programs that come with XAMPP. Same files as database/backup.ps1.
''' The login of the app may not do this, so the programs sign in as root, or with the login file from App.config.</summary>
Public Class BackupTool
    Private Const FinishedLine As String = "-- Dump completed"

    Private ReadOnly _database As Database
    Private ReadOnly _binFolder As String
    Private ReadOnly _loginFile As String

    Public ReadOnly Property Folder As String

    Public Sub New(database As Database, binFolder As String, folder As String, loginFile As String)
        _database = database
        _binFolder = binFolder
        _loginFile = loginFile
        Me.Folder = folder
    End Sub

    ''' <summary>The backups in the folder, newest first.</summary>
    Public Function GetFiles() As List(Of BackupFile)
        If Not Directory.Exists(Folder) Then Return New List(Of BackupFile)
        Return New DirectoryInfo(Folder).GetFiles(_database.Name & "_*.sql").OrderByDescending(Function(f) f.Name).
            Select(Function(f) New BackupFile With {.FullPath = f.FullName, .MadeAt = f.LastWriteTime, .Bytes = f.Length}).ToList()
    End Function

    ''' <summary>Saves the whole database into one new file.</summary>
    Public Function BackupAsync() As Task(Of BackupFile)
        Return Task.Run(AddressOf Backup)
    End Function

    Private Function Backup() As BackupFile
        Directory.CreateDirectory(Folder)
        Dim path = IO.Path.Combine(Folder, $"{_database.Name}_{Date.Now:yyyy-MM-dd_HHmmss}.sql")
        Try
            Run("mysqldump.exe", $"--single-transaction --routines --triggers --hex-blob --default-character-set=utf8mb4 ""--result-file={path}"" {_database.Name}", "")
            If Not IsFinished(path) Then Throw New IOException("The backup file is not complete.")
        Catch
            If File.Exists(path) Then File.Delete(path)
            Throw
        End Try
        Dim made As New FileInfo(path)
        Return New BackupFile With {.FullPath = made.FullName, .MadeAt = made.LastWriteTime, .Bytes = made.Length}
    End Function

    ''' <summary>Puts a backup in place of the running database. The file is tried in a separate database first,
    ''' and the data of now is saved in a new backup, which is returned.</summary>
    Public Function RestoreAsync(path As String) As Task(Of BackupFile)
        Return Task.Run(Function() Restore(path))
    End Function

    Private Function Restore(path As String) As BackupFile
        If Not IsFinished(path) Then Throw New BusinessException("This backup file is not complete. Choose another one.", Nothing)
        ' Such a file names its own database, so even the trial would write over the running one
        If File.ReadLines(path).Any(Function(line) line.StartsWith("USE ", StringComparison.OrdinalIgnoreCase) OrElse line.StartsWith("CREATE DATABASE", StringComparison.OrdinalIgnoreCase)) Then
            Throw New BusinessException("This file was made in another way and cannot be used here. Choose a backup made by this app.", Nothing)
        End If
        Dim trial = _database.Name & "_trial"
        Try
            RunSql($"DROP DATABASE IF EXISTS {trial}; CREATE DATABASE {trial} CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci")
            Run("mysql.exe", "--default-character-set=utf8mb4 " & trial, path)
            Dim fits = RunSql($"SELECT COUNT(*) FROM information_schema.tables WHERE table_schema = '{trial}' AND table_name IN ('customer_orders', 'company_info', 'activity_log')")
            If fits <> "3" Then Throw New BusinessException("This backup is from an older version of the system, so it cannot be used here.", Nothing)
            If RunSql($"SELECT COUNT(*) FROM {trial}.v_stock_mismatch") <> "0" Then Throw New BusinessException("The stock in this backup does not match its own history. Choose another one.", Nothing)
        Finally
            RunSql($"DROP DATABASE IF EXISTS {trial}")
        End Try

        Dim before = Backup()
        Try
            Run("mysql.exe", "--default-character-set=utf8mb4 " & _database.Name, path)
        Catch ex As Exception
            ' Half of it may be in place: go back to the data of a moment ago
            Try
                Run("mysql.exe", "--default-character-set=utf8mb4 " & _database.Name, before.FullPath)
            Catch second As Exception
                AppLog.WriteError("Restore a backup", ex)
                AppLog.WriteError("Go back after a failed restore", second)
                Throw New BusinessException($"The restore stopped half way. Nobody may work in the system now. Your data is safe in {before.FileName}: restore that file.", second)
            End Try
            Throw
        End Try
        Return before
    End Function

    ' A finished file ends with this line. Without it, the file was cut off.
    Private Shared Function IsFinished(path As String) As Boolean
        If Not File.Exists(path) Then Return False
        Dim last = File.ReadLines(path).LastOrDefault(Function(line) line.Trim() <> "")
        Return last IsNot Nothing AndAlso last.StartsWith(FinishedLine, StringComparison.Ordinal)
    End Function

    Private Function RunSql(sql As String) As String
        Return Run("mysql.exe", $"--skip-column-names --batch --execute ""{sql}""", "")
    End Function

    ''' <summary>Runs one program and returns what it wrote. The file, if any, is what it reads.</summary>
    Private Function Run(program As String, arguments As String, inputFile As String) As String
        ' The login file must come first, or the program refuses it
        Dim login = If(_loginFile = "", "--user=root", $"""--defaults-extra-file={_loginFile}""")
        Dim info As New ProcessStartInfo(Path.Combine(_binFolder, program), $"{login} --host={_database.Server} --port={_database.Port} {arguments}") With {
            .UseShellExecute = False, .CreateNoWindow = True, .RedirectStandardInput = True, .RedirectStandardOutput = True, .RedirectStandardError = True}
        Try
            Using work = Process.Start(info)
                Dim output = work.StandardOutput.ReadToEndAsync()
                Dim problems = work.StandardError.ReadToEndAsync()
                Try
                    If inputFile <> "" Then
                        Using source = File.OpenRead(inputFile)
                            source.CopyTo(work.StandardInput.BaseStream)
                        End Using
                    End If
                    work.StandardInput.Close()
                Catch ex As IOException When work.WaitForExit(5000) AndAlso work.ExitCode <> 0
                    ' It stopped reading because of an error: the reason is in what it wrote
                    AppLog.Write($"{program} stopped reading {Path.GetFileName(inputFile)}")
                End Try
                work.WaitForExit()
                If work.ExitCode <> 0 Then Throw New InvalidOperationException($"{program} stopped with code {work.ExitCode}. {problems.Result.Trim()}")
                Return output.Result.Trim()
            End Using
        Catch ex As Win32Exception
            Throw New BusinessException($"{program} was not found in {_binFolder}. Correct MySqlBinFolder in the config file of the app.", ex)
        End Try
    End Function
End Class
