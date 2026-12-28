Imports System.Collections.Generic
Imports System.Threading.Tasks

''' <summary>Who may sign in, and with which role (R13). For administrators only.</summary>
Public Class UsersPage
    Inherits ListPage(Of UserRow)

    Private ReadOnly _settings As SettingsService
    Private ReadOnly _me As UserAccount

    Public Sub New(settings As SettingsService, user As UserAccount)
        MyBase.New("Users", "Search name", "Add user")
        _settings = settings
        _me = user
        Filters.AddChip("", "Active")
        Filters.AddChip("OFF", "Switched off")
        Grid.AddTextColumn(NameOf(UserRow.FullName), "Name", 28)
        Grid.AddTextColumn(NameOf(UserRow.Username), "Username", 17)
        Grid.AddTextColumn(NameOf(UserRow.RoleName), "Role", 20)
        Grid.AddTextColumn(NameOf(UserRow.LastSignInText), "Last sign-in", 22)
        Grid.AddDrawnColumn(NameOf(UserRow.Status), "Status", 17)
        FinishLayout()
    End Sub

    Protected Overrides Function ReadAsync() As Task(Of List(Of UserRow))
        Return _settings.GetUsersAsync()
    End Function

    Protected Overrides Function KeyOf(row As UserRow) As Integer
        Return row.UserId
    End Function

    Protected Overrides Function LookOf(row As UserRow) As String
        Return $"{row.FullName}|{row.Username}|{row.RoleId}|{row.IsActive}|{row.LastSignIn}"
    End Function

    Protected Overrides Function IsIn(row As UserRow, filter As String) As Boolean
        Return row.IsActive = (filter = "")
    End Function

    Protected Overrides Function WordsOf(row As UserRow) As String()
        Return {row.FullName, row.Username, row.RoleName}
    End Function

    Protected Overrides ReadOnly Property NothingYet As String = "No users yet."

    Protected Overrides Sub ShowRow(row As UserRow)
        Dim isMe = row.UserId = _me.UserId
        Details.ShowHead("", row.FullName, row.Username & If(isMe, ", this is you", ""), row.Status)
        Details.ShowLines("Role: " & row.RoleName, "Last sign-in: " & Display.LowerFirst(row.LastSignInText), "Added " & Display.DateOnly(row.CreatedAt))
        Dim actions As New List(Of SideAction) From {
            New SideAction("Edit", ButtonKind.Primary, Sub() ShowDialogFor(New UserDialog(_settings, row, isMe), Function() "User saved"))}
        If row.IsActive AndAlso Not isMe Then
            actions.Add(New SideAction("Switch off", ButtonKind.Danger,
                Sub() ShowDialogFor(New AskDialog("Switch off " & row.FullName, "This person cannot sign in any more. What they did stays in the records.",
                    "Switch off", ButtonKind.Danger, "Switch off a user", Function(reason) SetActiveAsync(row, False)), Function() $"{row.FullName} switched off")))
        ElseIf Not row.IsActive Then
            actions.Add(New SideAction("Switch on", ButtonKind.Secondary, Sub() RunNow(Function() SetActiveAsync(row, True), $"{row.FullName} can sign in again", "Switch on a user")))
        End If
        Details.SetActions(actions.ToArray())
    End Sub

    Private Function SetActiveAsync(row As UserRow, isActive As Boolean) As Task
        Return _settings.SaveUserAsync(New UserRow With {.UserId = row.UserId, .Username = row.Username, .FullName = row.FullName, .RoleId = row.RoleId, .IsActive = isActive}, "")
    End Function

    Protected Overrides Sub OnAdd()
        ShowDialogFor(New UserDialog(_settings, Nothing, False), Function() "User added")
    End Sub
End Class
