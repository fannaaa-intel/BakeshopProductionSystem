Imports System.Collections.Generic
Imports System.Drawing
Imports System.Text.Json
Imports System.Threading.Tasks
Imports System.Windows.Forms
Imports Microsoft.Web.WebView2.Core

''' <summary>Hosts the login web page. The page only shows things: the password is checked here, through AuthService.</summary>
Public Class LoginForm
    Inherits AppForm

    ' The same columns as in login.css, painted until the page is ready
    Private Const PanelShare As Single = 0.55F
    Private Const HeaderHeight As Integer = 48

    Private ReadOnly _auth As AuthService
    Private ReadOnly _settings As UserSettings
    Private ReadOnly _startName As String
    Private ReadOnly _isLocked As Boolean
    Private ReadOnly _windowButtons As New WindowButtons With {.Anchor = AnchorStyles.Top Or AnchorStyles.Right, .Height = HeaderHeight, .BackColor = Theme.Back}
    Private ReadOnly _view As New WebPageView With {.Dock = DockStyle.Fill, .BackColor = Theme.Back}
    Private _busy As Boolean
    Private _user As UserAccount

    ''' <summary>The welcome is over: open the main window.</summary>
    Public Event SignedIn(user As UserAccount)

    ''' <summary>startName fills in the username. isLocked: the main window is waiting behind the login.</summary>
    Public Sub New(auth As AuthService, settings As UserSettings, startName As String, isLocked As Boolean)
        _auth = auth
        _settings = settings
        _startName = startName
        _isLocked = isLocked
        Text = "Sign in - BakeSync"
        _windowButtons.Left = ClientSize.Width - _windowButtons.Width
        Controls.Add(_view)
        Controls.Add(_windowButtons)
        _windowButtons.BringToFront()
        ScaleToDisplay()
        AddHandler _view.Paint, AddressOf PaintPanel
        AddHandler _view.MessageReceived, AddressOf OnPageMessage
    End Sub

    Protected Overrides Async Sub OnShown(e As EventArgs)
        MyBase.OnShown(e)
        Await OpenPageAsync()
    End Sub

    Protected Overrides Sub OnActivated(e As EventArgs)
        MyBase.OnActivated(e)
        _view.FocusPage()
    End Sub

    Private Async Function OpenPageAsync() As Task
        Dim isMissing = False
        Try
            Await _view.OpenAsync("login/index.html")
            Return
        Catch ex As WebView2RuntimeNotFoundException
            isMissing = True
            AppLog.WriteError("Open the login page", ex)
        Catch ex As Exception
            AppLog.WriteError("Open the login page", ex)
        End Try

        ' After installing, the app must start again, because WebView2 is looked up only once
        If IsDisposed Then Return
        Using dialog As New WebPageProblemDialog(isMissing)
            dialog.ShowDialog(Me)
        End Using
        Close()
    End Function

    Private Async Sub OnPageMessage(json As String)
        Try
            Using message = JsonDocument.Parse(json)
                Dim root = message.RootElement
                Select Case ReadText(root, "type")
                    Case "ready"
                        _view.Reveal()
                        SendToPage(New Dictionary(Of String, Object) From {
                            {"type", "init"},
                            {"username", _startName},
                            {"remember", _settings.RememberedUsername <> ""},
                            {"locked", _isLocked},
                            {"capsLock", IsKeyLocked(Keys.CapsLock)}})
                    Case "login"
                        Dim remember As JsonElement = Nothing
                        Dim keepName = root.TryGetProperty("remember", remember) AndAlso remember.ValueKind = JsonValueKind.True
                        Await SignInAsync(ReadText(root, "username"), ReadText(root, "password"), keepName)
                    Case "covered"
                        _windowButtons.BackColor = Theme.Surface
                    Case "loginDone"
                        If _user IsNot Nothing Then RaiseEvent SignedIn(_user)
                End Select
            End Using
        Catch ex As Exception
            AppErrors.Show(Me, ex, "Login page message")
        End Try
    End Sub

    Private Async Function SignInAsync(username As String, password As String, remember As Boolean) As Task
        If _busy OrElse _user IsNot Nothing Then Return
        _busy = True
        Dim reply As New Dictionary(Of String, Object) From {{"type", "loginResult"}, {"ok", False}}
        Try
            Dim result = Await _auth.SignInAsync(username, password)
            Select Case result.Outcome
                Case SignInOutcome.SignedIn
                    _user = result.User
                    _settings.RememberedUsername = If(remember, result.User.Username, "")
                    _settings.Save()
                    reply("ok") = True
                    reply("name") = result.User.FullName
                    reply("role") = result.User.RoleName
                Case SignInOutcome.Locked
                    reply("reason") = "locked"
                    reply("secondsLeft") = result.SecondsLeft
                Case Else
                    reply("reason") = "wrong"
            End Select
        Catch ex As Exception
            ' The page has its own words for this. The details go to the log only.
            AppLog.WriteError("Sign in", ex)
            reply("reason") = "error"
        Finally
            _busy = False
        End Try
        If Not IsDisposed Then SendToPage(reply)
    End Function

    Private Sub SendToPage(message As Dictionary(Of String, Object))
        _view.Send(JsonSerializer.Serialize(message))
    End Sub

    Private Shared Function ReadText(root As JsonElement, name As String) As String
        Dim value As JsonElement = Nothing
        If root.TryGetProperty(name, value) AndAlso value.ValueKind = JsonValueKind.String Then Return value.GetString()
        Return ""
    End Function

    Private Sub PaintPanel(sender As Object, e As PaintEventArgs)
        Using brush As New SolidBrush(Theme.Side)
            e.Graphics.FillRectangle(brush, 0, 0, CInt(_view.Width * PanelShare), _view.Height)
        End Using
    End Sub
End Class
