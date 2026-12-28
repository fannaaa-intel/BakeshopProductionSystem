Imports System.Linq
Imports System.Threading.Tasks

''' <summary>Adds or edits a person who may sign in.</summary>
Public Class UserDialog
    Inherits ActionDialog

    Private ReadOnly _settings As SettingsService
    Private ReadOnly _user As UserRow
    Private ReadOnly _fullName As New AppTextBox With {.MaxLength = 100}
    Private ReadOnly _username As New AppTextBox With {.MaxLength = 40}
    Private ReadOnly _role As New AppComboBox()
    Private ReadOnly _password As New AppTextBox With {.MaxLength = 72, .IsPassword = True}
    Private ReadOnly _again As New AppTextBox With {.MaxLength = 72, .IsPassword = True}

    ''' <summary>Without a user, it adds a new one. Nobody can change their own role.</summary>
    Public Sub New(settings As SettingsService, user As UserRow, isMe As Boolean)
        MyBase.New(If(user Is Nothing, "Add user", "Edit user"), "Save", ButtonKind.Primary, 640)
        _settings = settings
        _user = user
        AddPair("Full name", _fullName, "Username", _username)
        AddField("Role", _role)
        AddPair(If(user Is Nothing, $"Password, at least {SettingsService.MinPasswordLength} characters", "New password, empty keeps the old"), _password, "Password again", _again)
        _role.Enabled = Not isMe
        If user Is Nothing Then Return
        _fullName.Text = user.FullName
        _username.Text = user.Username
    End Sub

    Protected Overrides ReadOnly Property WorkName As String = "Save a user"

    Protected Overrides Async Sub OnShown(e As EventArgs)
        MyBase.OnShown(e)
        _fullName.FocusText()
        Try
            Dim roles = Await _settings.GetRolesAsync()
            If IsDisposed Then Return
            _role.SetChoices(roles, If(_user Is Nothing, roles.FirstOrDefault(Function(r) r.Name = "Production Staff"), roles.FirstOrDefault(Function(r) r.Id = _user.RoleId)))
        Catch ex As Exception
            Dim message = AppErrors.LoadMessageFor(ex, "Read the roles")
            If Not IsDisposed Then ShowProblem(message)
        End Try
    End Sub

    Protected Overrides Function WorkAsync() As Task
        Dim role = TryCast(_role.Chosen, Choice)
        If role Is Nothing Then Throw New BusinessException("Choose a role.", Nothing)
        If _password.Text <> _again.Text Then Throw New BusinessException("The two passwords are not the same.", Nothing)
        Return _settings.SaveUserAsync(New UserRow With {
            .UserId = If(_user Is Nothing, 0, _user.UserId), .FullName = _fullName.Text, .Username = _username.Text, .RoleId = role.Id,
            .IsActive = _user Is Nothing OrElse _user.IsActive}, _password.Text)
    End Function
End Class
