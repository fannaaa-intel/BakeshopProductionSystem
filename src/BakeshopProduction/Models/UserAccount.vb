''' <summary>The person who is signed in.</summary>
Public Class UserAccount
    Public Const LookOnlyMessage As String = "Your role can look, but not change anything."

    Public Property UserId As Integer
    Public Property Username As String = ""
    Public Property FullName As String = ""
    Public Property RoleName As String = ""

    ''' <summary>May create, start, record, complete and cancel (ARCHITECTURE.md section 10). A role we do not know may only look.</summary>
    Public ReadOnly Property CanEdit As Boolean
        Get
            Return RoleName = "Administrator" OrElse RoleName = "Production Staff"
        End Get
    End Property

    ''' <summary>The services call this before every change. Hiding a button is not enough.</summary>
    Public Sub CheckCanEdit()
        If Not CanEdit Then Throw New BusinessException(LookOnlyMessage, Nothing)
    End Sub
End Class
