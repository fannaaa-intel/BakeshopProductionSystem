Imports System.Collections.Generic
Imports System.Data
Imports System.Linq
Imports System.Threading.Tasks
Imports MySqlConnector

''' <summary>Users, company information and the system log.</summary>
Public Class SettingsRepository
    ''' <summary>The log page never loads more rows than this. Older ones are found with the search and the dates.</summary>
    Public Const MaxLogRows As Integer = 200

    Private ReadOnly _database As Database

    Public Sub New(database As Database)
        _database = database
    End Sub

    ''' <summary>People who can work here, or could before. The hash is not read.</summary>
    Public Function GetUsersAsync() As Task(Of List(Of UserRow))
        Return _database.QueryAsync(
            "SELECT u.user_id, u.username, u.full_name, u.role_id, r.role_name, u.is_active, u.created_at, a.last_sign_in
               FROM users u JOIN roles r ON r.role_id = u.role_id
               LEFT JOIN (SELECT username, MAX(attempted_at) AS last_sign_in FROM login_attempts WHERE was_successful = 1 GROUP BY username) a
                      ON a.username = u.username
              ORDER BY u.is_active DESC, u.full_name", Nothing,
            Function(row) New UserRow With {
                .UserId = row.Number("user_id"), .Username = row.Text("username"), .FullName = row.Text("full_name"),
                .RoleId = row.Number("role_id"), .RoleName = row.Text("role_name"), .IsActive = row.Number("is_active") = 1,
                .CreatedAt = row.Moment("created_at").Value, .LastSignIn = row.Moment("last_sign_in")})
    End Function

    Public Function GetRolesAsync() As Task(Of List(Of Choice))
        Return _database.QueryAsync("SELECT role_id, role_name FROM roles ORDER BY role_id", Nothing,
            Function(row) New Choice(row.Number("role_id"), row.Text("role_name")))
    End Function

    ''' <summary>User id 0 adds a user. An empty hash keeps the password.</summary>
    Public Function SaveUserAsync(user As UserRow, passwordHash As String, actingUserId As Integer) As Task
        Return _database.CallAsync("sp_save_user",
            Sub(p)
                p.AddWithValue("p_target_id", If(user.UserId = 0, DBNull.Value, CObj(user.UserId)))
                p.AddWithValue("p_username", user.Username)
                p.AddWithValue("p_full_name", user.FullName)
                p.AddWithValue("p_role_id", user.RoleId)
                p.AddWithValue("p_is_active", If(user.IsActive, 1, 0))
                p.AddWithValue("p_password_hash", If(passwordHash = "", DBNull.Value, CObj(passwordHash)))
                p.AddWithValue("p_user_id", actingUserId)
                p.Add(New MySqlParameter("p_saved_id", MySqlDbType.UInt32) With {.Direction = ParameterDirection.Output})
            End Sub)
    End Function

    Public Async Function GetCompanyAsync() As Task(Of CompanyInfo)
        Return (Await _database.QueryAsync("SELECT shop_name, address, contact_no, email FROM company_info", Nothing,
            Function(row) New CompanyInfo With {.ShopName = row.Text("shop_name"), .Address = row.Text("address"),
                .ContactNo = row.Text("contact_no"), .Email = row.Text("email")}).ConfigureAwait(False)).Single()
    End Function

    Public Function SaveCompanyAsync(company As CompanyInfo, userId As Integer) As Task
        Return _database.CallAsync("sp_save_company",
            Sub(p)
                p.AddWithValue("p_shop_name", company.ShopName)
                p.AddWithValue("p_address", company.Address)
                p.AddWithValue("p_contact_no", company.ContactNo)
                p.AddWithValue("p_email", company.Email)
                p.AddWithValue("p_user_id", userId)
            End Sub)
    End Function

    ''' <summary>What people did, newest first. An empty kind means everything; without days, all days.</summary>
    Public Async Function GetLogAsync(kind As String, search As String, firstDay As Date?, lastDay As Date?) As Task(Of LogList)
        Const Matches = " FROM v_system_log l
              WHERE (@kind = '' OR l.kind = @kind)
                AND (@search = '' OR INSTR(l.person, @search) > 0 OR INSTR(l.action, @search) > 0 OR INSTR(l.detail, @search) > 0)
                AND (@first IS NULL OR l.happened_at >= @first) AND (@last IS NULL OR l.happened_at < @last + INTERVAL 1 DAY)"
        Dim addParameters As Action(Of MySqlParameterCollection) =
            Sub(p)
                p.AddWithValue("@kind", kind)
                p.AddWithValue("@search", search)
                p.AddDay("@first", firstDay)
                p.AddDay("@last", lastDay)
                p.AddWithValue("@max", MaxLogRows)
            End Sub
        Dim rows = _database.QueryAsync("SELECT l.log_key, l.happened_at, l.kind, l.person, l.action, l.detail" & Matches & " ORDER BY l.happened_at DESC, l.log_key DESC LIMIT @max",
            addParameters,
            Function(row) New LogRow With {.Key = row.Text("log_key"), .HappenedAt = row.Moment("happened_at").Value, .Kind = row.Text("kind"), .Person = row.Text("person"),
                .Action = row.Text("action"), .Detail = row.Text("detail")})
        Dim total = _database.QueryAsync("SELECT CAST(COUNT(*) AS SIGNED) AS found" & Matches, addParameters, Function(row) row.Number("found"))
        Await Task.WhenAll(rows, total).ConfigureAwait(False)
        Return New LogList With {.Rows = rows.Result, .Total = total.Result.Single()}
    End Function

    Public Function LogAsync(action As String, detail As String, userId As Integer) As Task
        Return _database.CallAsync("sp_log_activity",
            Sub(p)
                p.AddWithValue("p_action", action)
                p.AddWithValue("p_detail", If(detail.Length > 255, detail.Substring(0, 255), detail))
                p.AddWithValue("p_user_id", userId)
            End Sub)
    End Function
End Class
