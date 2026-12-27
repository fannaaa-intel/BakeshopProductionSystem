Imports System.Collections.Generic
Imports System.Threading.Tasks

Public Enum SignInOutcome
    SignedIn
    ''' <summary>Wrong username or password. Never say which one.</summary>
    Wrong
    Locked
End Enum

Public Class SignInResult
    Public Property Outcome As SignInOutcome
    Public Property User As UserAccount
    Public Property SecondsLeft As Integer
End Class

''' <summary>Checks who may sign in (ARCHITECTURE.md section 10).</summary>
Public Class AuthService
    Public Const MaxWrongTries As Integer = 5
    Public Const LockSeconds As Integer = 15 * 60
    Private Const MaxUsernameLength As Integer = 40

    ' No password belongs to this hash. Checking it makes an unknown username take as long as a known one.
    Private Const NobodyHash As String = "$2a$11$abcdefghijklmnopqrstuuA1km.2Ffbxh4BmlBcPjbFCXNvXM7c8G"

    Private ReadOnly _users As UserRepository

    Public Sub New(users As UserRepository)
        _users = users
    End Sub

    Public Async Function SignInAsync(username As String, password As String) As Task(Of SignInResult)
        ' The same cut that sp_record_login makes, so tries are found again
        Dim name = If(username, "").Trim()
        If name.Length > MaxUsernameLength Then name = name.Substring(0, MaxUsernameLength)

        Dim secondsLeft = SecondsLocked(Await _users.GetRecentAttemptsAsync(name).ConfigureAwait(False))
        If secondsLeft > 0 Then
            Await _users.RecordAttemptAsync(name, False).ConfigureAwait(False)
            Return New SignInResult With {.Outcome = SignInOutcome.Locked, .SecondsLeft = secondsLeft}
        End If

        Dim found = Await _users.FindAsync(name).ConfigureAwait(False)
        Dim hash = If(found Is Nothing, NobodyHash, found.PasswordHash)
        Dim matches = Await Task.Run(Function() BCrypt.Net.BCrypt.Verify(If(password, ""), hash)).ConfigureAwait(False)
        Dim ok = matches AndAlso found IsNot Nothing AndAlso found.IsActive

        Await _users.RecordAttemptAsync(name, ok).ConfigureAwait(False)
        If ok Then Return New SignInResult With {.Outcome = SignInOutcome.SignedIn, .User = found.User}

        ' This may have been the last allowed try
        secondsLeft = SecondsLocked(Await _users.GetRecentAttemptsAsync(name).ConfigureAwait(False))
        If secondsLeft > 0 Then Return New SignInResult With {.Outcome = SignInOutcome.Locked, .SecondsLeft = secondsLeft}
        Return New SignInResult With {.Outcome = SignInOutcome.Wrong}
    End Function

    ''' <summary>How long the username stays locked, or 0. Five wrong tries in a row start a lock.
    ''' Tries made during a lock do not count, so they cannot make it longer.</summary>
    Public Shared Function SecondsLocked(attempts As IEnumerable(Of SignInAttempt)) As Integer
        Dim wrong = 0
        Dim lockStart As Long? = Nothing
        For Each attempt In attempts
            If lockStart.HasValue AndAlso lockStart.Value - attempt.SecondsAgo < LockSeconds Then Continue For
            If attempt.WasSuccessful Then
                wrong = 0
            Else
                wrong += 1
                If wrong = MaxWrongTries Then
                    lockStart = attempt.SecondsAgo
                    wrong = 0
                End If
            End If
        Next
        If Not lockStart.HasValue Then Return 0
        Return CInt(Math.Max(0L, LockSeconds - lockStart.Value))
    End Function
End Class
