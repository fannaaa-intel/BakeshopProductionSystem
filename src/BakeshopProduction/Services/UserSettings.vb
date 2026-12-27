Imports System.IO
Imports System.Text.Json

''' <summary>Choices kept on this computer for this Windows user. Never holds a password.</summary>
Public NotInheritable Class UserSettings
    Private Shared ReadOnly FilePath As String = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Bakeshop", "settings.json")

    ''' <summary>Empty if nobody asked to be remembered.</summary>
    Public Property RememberedUsername As String = ""

    Public Shared Function Load() As UserSettings
        Try
            If File.Exists(FilePath) Then
                Return If(JsonSerializer.Deserialize(Of UserSettings)(File.ReadAllText(FilePath)), New UserSettings())
            End If
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException OrElse TypeOf ex Is JsonException
            AppLog.WriteError("Read the settings file", ex)
        End Try
        Return New UserSettings()
    End Function

    ''' <summary>A failure is only logged: it must not stop the sign-in.</summary>
    Public Sub Save()
        Try
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath))
            File.WriteAllText(FilePath, JsonSerializer.Serialize(Me))
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
            AppLog.WriteError("Save the settings file", ex)
        End Try
    End Sub
End Class
