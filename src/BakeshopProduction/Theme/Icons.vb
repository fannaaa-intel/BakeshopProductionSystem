''' <summary>Icons from Segoe MDL2 Assets, the icon font that comes with Windows.</summary>
Public NotInheritable Class Icons
    Private Sub New()
    End Sub

    Public Shared ReadOnly Property Add As String = Glyph(&HE710)
    Public Shared ReadOnly Property Close As String = Glyph(&HE711)
    Public Shared ReadOnly Property Refresh As String = Glyph(&HE72C)
    Public Shared ReadOnly Property Check As String = Glyph(&HE73E)
    Public Shared ReadOnly Property Delete As String = Glyph(&HE74D)
    Public Shared ReadOnly Property Play As String = Glyph(&HE768)
    Public Shared ReadOnly Property Warning As String = Glyph(&HE7BA)
    Public Shared ReadOnly Property Info As String = Glyph(&HE946)

    Private Shared Function Glyph(code As Integer) As String
        Return Char.ConvertFromUtf32(code)
    End Function
End Class
