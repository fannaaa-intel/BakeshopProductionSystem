Imports System.Collections.Generic
Imports System.Threading.Tasks

''' <summary>Backup and restore from inside the app, for administrators only. Each one is written in the system log.</summary>
Public Class BackupService
    Private ReadOnly _tool As BackupTool
    Private ReadOnly _settings As SettingsRepository
    Private ReadOnly _user As UserAccount

    Public Sub New(tool As BackupTool, settings As SettingsRepository, user As UserAccount)
        _tool = tool
        _settings = settings
        _user = user
    End Sub

    Public ReadOnly Property Folder As String
        Get
            Return _tool.Folder
        End Get
    End Property

    Public Function GetFilesAsync() As Task(Of List(Of BackupFile))
        _user.CheckIsAdmin()
        Return Task.Run(AddressOf _tool.GetFiles)
    End Function

    Public Async Function BackupAsync() As Task(Of BackupFile)
        _user.CheckIsAdmin()
        Dim made = Await _tool.BackupAsync().ConfigureAwait(False)
        Await LogAsync("Made a backup", made.FileName).ConfigureAwait(False)
        Return made
    End Function

    ''' <summary>Returns the backup of the data that was replaced.</summary>
    Public Async Function RestoreAsync(file As BackupFile) As Task(Of BackupFile)
        _user.CheckIsAdmin()
        Dim before = Await _tool.RestoreAsync(file.FullPath).ConfigureAwait(False)
        Await LogAsync("Restored a backup", file.FileName).ConfigureAwait(False)
        Return before
    End Function

    ' The work is done. A failed log line must not look like a failed backup.
    ' After a restore the user may not even exist in the older data.
    Private Async Function LogAsync(action As String, detail As String) As Task
        Try
            Await _settings.LogAsync(action, detail, _user.UserId).ConfigureAwait(False)
        Catch ex As Exception
            AppLog.WriteError("Write in the system log: " & action, ex)
        End Try
    End Function
End Class
