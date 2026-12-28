Imports System.Drawing
Imports System.Windows.Forms

''' <summary>Round status label. The code gives the colours, the text says it in words.</summary>
Public Class StatusPill
    Inherits Control

    Private _code As String = ""

    Public Sub New()
        SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or
                 ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
        SetStyle(ControlStyles.Selectable, False)
        AutoSize = True
        AccessibleRole = AccessibleRole.StaticText
    End Sub

    ''' <summary>Shows a status_code and status_name (or state) from the database.</summary>
    Public Sub SetStatus(code As String, name As String)
        _code = code
        Text = name
        Size = GetPreferredSize(Size.Empty)
        Invalidate()
    End Sub

    Public Overrides Function GetPreferredSize(proposedSize As Size) As Size
        Return Draw.PillSize(Text)
    End Function

    ' The size is already in real pixels, so the form must not scale it a second time
    Protected Overrides Sub ScaleControl(factor As SizeF, specified As BoundsSpecified)
        MyBase.ScaleControl(factor, specified)
        Size = GetPreferredSize(Size.Empty)
    End Sub

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        e.Graphics.Clear(If(Parent Is Nothing, Theme.Surface, Parent.BackColor))
        If Text <> "" Then Draw.StatusLabel(e.Graphics, ClientRectangle, Text, Theme.StatusColors(_code))
    End Sub
End Class
