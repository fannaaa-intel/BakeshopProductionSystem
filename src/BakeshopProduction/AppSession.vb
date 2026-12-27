Imports System.Linq
Imports System.Windows.Forms

''' <summary>Decides which window is open: the login or the main window. Closing it ends the app.</summary>
Public Class AppSession
    Inherits ApplicationContext

    Private ReadOnly _database As New Database(AppSettings.ConnectionString)
    Private ReadOnly _settings As UserSettings = UserSettings.Load()
    Private ReadOnly _idle As New IdleWatch(AppSettings.LockAfter)
    ' The main window, hidden while the app is locked. Nothing is lost if the same person comes back.
    Private _locked As MainForm

    Public Sub New()
        AddHandler _idle.Idle, AddressOf Lock
        ShowLogin(_settings.RememberedUsername, False)
    End Sub

    Private Sub ShowLogin(username As String, isLocked As Boolean)
        Dim login As New LoginForm(New AuthService(New UserRepository(_database)), _settings, username, isLocked)
        AddHandler login.SignedIn, AddressOf OpenMain
        MainForm = login
        login.Show()
    End Sub

    Private Sub OpenMain(user As UserAccount)
        Dim login = MainForm
        Dim main = _locked
        _locked = Nothing
        ' Another person, or a changed role: start again at the dashboard
        If main IsNot Nothing AndAlso (main.User.UserId <> user.UserId OrElse main.User.RoleName <> user.RoleName) Then
            main.Dispose()
            main = Nothing
        End If
        If main Is Nothing Then
            main = New MainForm(New AppServices(_database, user))
            AddHandler main.SignOutRequested, AddressOf SignOut
        End If

        ' The new window opens on top before the login closes, so the desktop never shows through
        MainForm = main
        main.Show()
        login.Close()
        _idle.Start()
    End Sub

    Private Sub SignOut()
        Dim main = MainForm
        _idle.Stop()
        ShowLogin(_settings.RememberedUsername, False)
        main.Close()
    End Sub

    Private Sub Lock()
        Dim main = TryCast(MainForm, BakeshopProduction.MainForm)
        If main Is Nothing Then Return
        ' Small windows on top would stay visible beside the login
        For Each dialog In Application.OpenForms.OfType(Of AppDialog)().ToList()
            dialog.Close()
        Next
        _locked = main
        ShowLogin(main.User.Username, True)
        main.Hide()
    End Sub

    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing Then
            _idle.Dispose()
            _locked?.Dispose()
        End If
        MyBase.Dispose(disposing)
    End Sub
End Class
