Imports System.Windows.Forms

''' <summary>Decides which window is open: first the login, then the main window. Closing either one ends the app.</summary>
Public Class AppSession
    Inherits ApplicationContext

    Private ReadOnly _database As New Database(AppSettings.ConnectionString)

    Public Sub New()
        Dim login As New LoginForm(New AuthService(New UserRepository(_database)), UserSettings.Load())
        AddHandler login.SignedIn, AddressOf OpenMain
        MainForm = login
        login.Show()
    End Sub

    Private Sub OpenMain(user As UserAccount)
        Dim login = MainForm
        ' The new window opens on top before the login closes, so the desktop never shows through
        MainForm = New MainForm(user)
        MainForm.Show()
        login.Close()
    End Sub
End Class
