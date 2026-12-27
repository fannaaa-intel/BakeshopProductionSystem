Imports System.Drawing
Imports System.Windows.Forms

''' <summary>White panel with 8 px corners and a thin border.</summary>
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
        Draw.Box(e.Graphics, ClientRectangle, Theme.Px(Theme.PanelRadius), BackColor, Theme.Line)
    End Sub
End Class
