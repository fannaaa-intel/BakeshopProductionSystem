Imports System.Collections.Generic
Imports System.Threading.Tasks

''' <summary>Users, company information and the system log. For administrators only, also for looking.</summary>
Public Class SettingsService
    Public Const MinPasswordLength As Integer = 8
    ''' <summary>BCrypt does not look at more than this, in bytes.</summary>
    Private Const MaxPasswordBytes As Integer = 72

    Private ReadOnly _settings As SettingsRepository
    Private ReadOnly _user As UserAccount

    Public Sub New(settings As SettingsRepository, user As UserAccount)
        _settings = settings
        _user = user
    End Sub

    Public Async Function GetUsersAsync() As Task(Of List(Of UserRow))
        _user.CheckIsAdmin()
        Return Await _settings.GetUsersAsync().ConfigureAwait(False)
    End Function

    Public Function GetRolesAsync() As Task(Of List(Of Choice))
        Return _settings.GetRolesAsync()
    End Function

    ''' <summary>An empty password keeps the old one. The database only gets the BCrypt hash.</summary>
    Public Async Function SaveUserAsync(user As UserRow, password As String) As Task
        _user.CheckIsAdmin()
        Dim hash = ""
        If password <> "" OrElse user.UserId = 0 Then
            If password.Length < MinPasswordLength Then Throw New BusinessException($"The password needs at least {MinPasswordLength} characters.", Nothing)
            If System.Text.Encoding.UTF8.GetByteCount(password) > MaxPasswordBytes Then Throw New BusinessException("This password is too long. Use 72 characters or less.", Nothing)
            hash = Await Task.Run(Function() BCrypt.Net.BCrypt.HashPassword(password, 11)).ConfigureAwait(False)
        End If
        Await _settings.SaveUserAsync(user, hash, _user.UserId).ConfigureAwait(False)
    End Function

    Public Function GetCompanyAsync() As Task(Of CompanyInfo)
        Return _settings.GetCompanyAsync()
    End Function

    Public Async Function SaveCompanyAsync(company As CompanyInfo) As Task
        _user.CheckIsAdmin()
        Await _settings.SaveCompanyAsync(company, _user.UserId).ConfigureAwait(False)
    End Function

    Public Async Function GetLogAsync(kind As String, search As String, firstDay As Date?, lastDay As Date?) As Task(Of LogList)
        _user.CheckIsAdmin()
        Return Await _settings.GetLogAsync(kind, search, firstDay, lastDay).ConfigureAwait(False)
    End Function
End Class
