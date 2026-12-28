Imports System.Drawing
Imports System.Windows.Forms

''' <summary>White card with round corners, a thin edge and a soft shadow. A tinted one lies flat.</summary>
Public Class AppPanel
    Inherits Panel

    Public Sub New()
        SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or
                 ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
        BackColor = Theme.Surface
        Padding = New Padding(Theme.Gap)
    End Sub

    Protected Overrides Sub OnPaintBackground(e As PaintEventArgs)
        e.Graphics.Clear(If(Parent Is Nothing, Theme.Back, Parent.BackColor))
        If BackColor = Theme.Surface Then
            Draw.Card(e.Graphics, ClientRectangle, Theme.Px(Theme.PanelRadius), BackColor)
        Else
            Draw.Box(e.Graphics, ClientRectangle, Theme.Px(Theme.PanelRadius), BackColor, Theme.Line)
        End If
    End Sub
End Class
