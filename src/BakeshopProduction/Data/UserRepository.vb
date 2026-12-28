Imports System.Collections.Generic
Imports System.Linq
Imports System.Threading.Tasks

''' <summary>What the sign-in needs to check one user. The hash never leaves AuthService.</summary>
Public Class SignInRecord
    Public Property User As UserAccount
    Public Property PasswordHash As String = ""
    Public Property IsActive As Boolean
End Class

''' <summary>One sign-in try. The age comes from the database clock, so a wrong computer clock changes nothing.</summary>
Public Structure SignInAttempt
    Public ReadOnly Property WasSuccessful As Boolean
    Public ReadOnly Property SecondsAgo As Long

    Public Sub New(wasSuccessful As Boolean, secondsAgo As Long)
        Me.WasSuccessful = wasSuccessful
        Me.SecondsAgo = secondsAgo
    End Sub
End Structure

Public Class UserRepository
    Private ReadOnly _database As Database

    Public Sub New(database As Database)
        _database = database
    End Sub

    ''' <summary>The user with this username, or Nothing.</summary>
    Public Async Function FindAsync(username As String) As Task(Of SignInRecord)
        Dim rows = Await _database.QueryAsync(
            "SELECT u.user_id, u.username, u.full_name, u.password_hash, CAST(u.is_active AS SIGNED) AS is_active, r.role_name
             FROM users u JOIN roles r ON r.role_id = u.role_id
             WHERE u.username = @username",
            Sub(p) p.AddWithValue("@username", username),
            Function(row) New SignInRecord With {
                .User = New UserAccount With {
                    .UserId = row.Number("user_id"),
                    .Username = row.Text("username"),
                    .FullName = row.Text("full_name"),
                    .RoleName = row.Text("role_name")},
                .PasswordHash = row.Text("password_hash"),
                .IsActive = row.Number("is_active") = 1}).ConfigureAwait(False)
        Return rows.FirstOrDefault()
    End Function

    ''' <summary>The role this person has now, or an empty text if they may not sign in any more.</summary>
    Public Async Function GetRoleNowAsync(userId As Integer) As Task(Of String)
        Dim rows = Await _database.QueryAsync(
            "SELECT r.role_name FROM users u JOIN roles r ON r.role_id = u.role_id WHERE u.user_id = @id AND u.is_active = 1",
            Sub(p) p.AddWithValue("@id", userId),
            Function(row) row.Text("role_name")).ConfigureAwait(False)
        Return If(rows.FirstOrDefault(), "")
    End Function

    ''' <summary>The tries of the last 24 hours for this username, oldest first.</summary>
    Public Function GetRecentAttemptsAsync(username As String) As Task(Of List(Of SignInAttempt))
        Return _database.QueryAsync(
            "SELECT CAST(was_successful AS SIGNED) AS was_successful, TIMESTAMPDIFF(SECOND, attempted_at, NOW()) AS seconds_ago
             FROM login_attempts
             WHERE username = @username AND attempted_at > NOW() - INTERVAL 24 HOUR
             ORDER BY attempt_id",
            Sub(p) p.AddWithValue("@username", username),
            Function(row) New SignInAttempt(row.Number("was_successful") = 1, row.GetInt64(row.GetOrdinal("seconds_ago"))))
    End Function

    Public Function RecordAttemptAsync(username As String, wasSuccessful As Boolean) As Task
        Return _database.CallAsync("sp_record_login",
            Sub(p)
                p.AddWithValue("p_username", username)
                p.AddWithValue("p_success", If(wasSuccessful, 1, 0))
            End Sub)
    End Function
End Class
