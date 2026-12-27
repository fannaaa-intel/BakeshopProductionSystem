Imports System.Diagnostics
Imports System.IO
Imports System.Linq
Imports System.Text
Imports System.Text.RegularExpressions

''' <summary>One log file a day in the user's local app data folder. Passwords are removed before anything is written.</summary>
Public NotInheritable Class AppLog
    Private Const KeepDays As Integer = 30
    Private Shared ReadOnly Gate As New Object()

    ' "password":"abc" in a message, and password=abc; in a connection string, up to the semicolon
    ' or the end of the line. Keeps the server's own "(using password: YES)".
    Private Shared ReadOnly PasswordPattern As New Regex(
        "(?<name>\b(?:password|passwd|pwd)\b[""']?\s*[=:](?>\s*))(?!(?:YES|NO)\))(?:""(?:\\.|[^""\\])*""|'[^']*'|[^;\r\n]+)",
        RegexOptions.IgnoreCase Or RegexOptions.CultureInvariant)

    Private Sub New()
    End Sub

    Public Shared ReadOnly Property Folder As String = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Bakeshop", "Logs")

    Public Shared Sub WriteError(where As String, ex As Exception)
        Write("ERROR " & where & Environment.NewLine & ex.ToString())
    End Sub

    Public Shared Sub Write(text As String)
        Dim entry = $"{Date.Now:yyyy-MM-dd HH:mm:ss.fff} {RemovePasswords(text)}{Environment.NewLine}"
        Try
            SyncLock Gate
                Directory.CreateDirectory(Folder)
                Dim today = Path.Combine(Folder, $"bakeshop-{Date.Now:yyyy-MM-dd}.log")
                If Not File.Exists(today) Then DeleteOldFiles()
                File.AppendAllText(today, entry, Encoding.UTF8)
            End SyncLock
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
            ' A full disk or a locked file must not stop the user's work
            Trace.WriteLine("Cannot write the log: " & ex.Message)
        End Try
    End Sub

    Public Shared Function RemovePasswords(text As String) As String
        Return PasswordPattern.Replace(text, "${name}***")
    End Function

    Private Shared Sub DeleteOldFiles()
        For Each old In New DirectoryInfo(Folder).GetFiles("bakeshop-*.log").
                Where(Function(f) f.LastWriteTime < Date.Now.AddDays(-KeepDays))
            old.Delete()
        Next
    End Sub
End Class
