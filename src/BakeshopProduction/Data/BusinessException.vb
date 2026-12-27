''' <summary>A rule was broken. The message is safe to show to the user as it is.</summary>
Public Class BusinessException
    Inherits Exception

    Public Sub New(message As String, inner As Exception)
        MyBase.New(message, inner)
    End Sub
End Class
