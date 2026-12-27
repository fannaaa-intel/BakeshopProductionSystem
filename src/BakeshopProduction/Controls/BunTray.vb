Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Windows.Forms

''' <summary>A tray of 24 buns that fills as good pieces are recorded, as on the dashboard. Only a full plan fills the tray.</summary>
Public Class BunTray
    Inherits Control

    Private Const Buns As Integer = 24
    Private Const PerRow As Integer = 12

    Private ReadOnly _timer As New Timer With {.Interval = 15}
    Private _shown As Double
    Private _target As Integer

    Public Sub New()
        SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
        SetStyle(ControlStyles.Selectable, False)
        Size = New Size(280, 56)
        AccessibleRole = AccessibleRole.ProgressBar
        AddHandler _timer.Tick, AddressOf MoveCloser
    End Sub

    Public Sub SetProgress(done As Decimal, total As Decimal, Optional animate As Boolean = True)
        Dim share = If(total <= 0, 0D, done / total)
        _target = If(share <= 0, 0, If(share >= 1, Buns, Math.Min(Buns - 1, Math.Max(1, CInt(Math.Floor(share * Buns))))))
        AccessibleName = $"{Display.Quantity(done, 0)} of {Display.Quantity(total, 0)} good pieces"
        If animate AndAlso SystemInformation.UIEffectsEnabled Then
            _timer.Start()
        Else
            _timer.Stop()
            _shown = _target
        End If
        Invalidate()
    End Sub

    ' One bun after the other
    Private Sub MoveCloser(sender As Object, e As EventArgs)
        Dim pace = Math.Max(0.35, Math.Abs(_target - _shown) / 14)
        _shown = If(Math.Abs(_target - _shown) <= pace, _target, _shown + Math.Sign(_target - _shown) * pace)
        If _shown = _target Then _timer.Stop()
        Invalidate()
    End Sub

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        Dim g = e.Graphics
        g.Clear(If(Parent Is Nothing, Theme.Surface, Parent.BackColor))
        g.SmoothingMode = SmoothingMode.AntiAlias
        Dim stepX = CSng(Width / PerRow), stepY = CSng(Height / 2)
        Dim wide = Math.Min(stepX * 0.8F, stepY * 0.95F)
        Using empty As New SolidBrush(Theme.Head), crust As New SolidBrush(Theme.Crust)
            For i = 0 To Buns - 1
                Dim x = (i Mod PerRow + 0.5F) * stepX, y = (i \ PerRow + 0.5F) * stepY
                DrawBun(g, empty, x, y, wide)
                Dim part = CSng(Math.Max(0, Math.Min(1, _shown - i)))
                If part > 0 Then DrawBun(g, crust, x, y, wide * part)
            Next
        End Using
    End Sub

    ' Round on top, nearly flat below, the same shape as on the dashboard
    Private Shared Sub DrawBun(g As Graphics, brush As Brush, middleX As Single, middleY As Single, wide As Single)
        Dim high = wide * 0.78F, left = middleX - wide / 2, top = middleY - high / 2
        Dim round = high * 1.1F, flat = high * 0.5F
        Using path As New GraphicsPath()
            path.AddArc(left, top, round, round, 180, 90)
            path.AddArc(left + wide - round, top, round, round, 270, 90)
            path.AddArc(left + wide - flat, top + high - flat, flat, flat, 0, 90)
            path.AddArc(left, top + high - flat, flat, flat, 90, 90)
            path.CloseFigure()
            g.FillPath(brush, path)
        End Using
    End Sub

    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing Then _timer.Dispose()
        MyBase.Dispose(disposing)
    End Sub
End Class
