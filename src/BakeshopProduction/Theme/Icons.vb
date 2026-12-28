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

    ' Menu
    Public Shared ReadOnly Property Home As String = Glyph(&HE80F)
    Public Shared ReadOnly Property List As String = Glyph(&HE8FD)
    Public Shared ReadOnly Property Book As String = Glyph(&HE82D)
    Public Shared ReadOnly Property Box As String = Glyph(&HE7B8)
    Public Shared ReadOnly Property StockCheck As String = Glyph(&HE9D5)
    Public Shared ReadOnly Property Movements As String = Glyph(&HE8CB)
    Public Shared ReadOnly Property Production As String = Glyph(&HE9F5)
    Public Shared ReadOnly Property Calendar As String = Glyph(&HE787)
    Public Shared ReadOnly Property Tag As String = Glyph(&HE8EC)
    Public Shared ReadOnly Property Cart As String = Glyph(&HE7BF)
    Public Shared ReadOnly Property Shop As String = Glyph(&HE719)
    Public Shared ReadOnly Property Report As String = Glyph(&HE9D2)
    Public Shared ReadOnly Property Settings As String = Glyph(&HE713)
    Public Shared ReadOnly Property People As String = Glyph(&HE716)
    Public Shared ReadOnly Property Company As String = Glyph(&HE821)
    Public Shared ReadOnly Property History As String = Glyph(&HE81C)
    Public Shared ReadOnly Property Backup As String = Glyph(&HE777)
    Public Shared ReadOnly Property Ingredients As String = Glyph(&HE9F9)
    Public Shared ReadOnly Property SignOut As String = Glyph(&HF3B1)

    Public Shared ReadOnly Property Subtract As String = Glyph(&HE738)
    Public Shared ReadOnly Property Edit As String = Glyph(&HE70F)
    Public Shared ReadOnly Property Export As String = Glyph(&HE896)
    Public Shared ReadOnly Property Folder As String = Glyph(&HE838)
    Public Shared ReadOnly Property Search As String = Glyph(&HE721)

    ' Window
    Public Shared ReadOnly Property Minimize As String = Glyph(&HE921)
    Public Shared ReadOnly Property Maximize As String = Glyph(&HE922)
    Public Shared ReadOnly Property Restore As String = Glyph(&HE923)
    Public Shared ReadOnly Property CloseWindow As String = Glyph(&HE8BB)
    Public Shared ReadOnly Property ChevronDown As String = Glyph(&HE70D)
    Public Shared ReadOnly Property ChevronUp As String = Glyph(&HE70E)
    Public Shared ReadOnly Property ChevronRight As String = Glyph(&HE76C)

    Private Shared Function Glyph(code As Integer) As String
        Return Char.ConvertFromUtf32(code)
    End Function
End Class
