Imports System.Drawing
Imports System.Windows.Forms

''' <summary>Shows how much is done. Fills smoothly to a new value.</summary>
Public Class AppProgressBar
    Inherits Control

    Private ReadOnly _timer As New Timer With {.Interval = 15}
    Private _shown As Double
    Private _target As Double

    Public Sub New()
        SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or
                 ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
        SetStyle(ControlStyles.Selectable, False)
        Size = New Size(240, 8)
        AccessibleRole = AccessibleRole.ProgressBar
        AddHandler _timer.Tick, AddressOf MoveCloser
    End Sub

    ''' <summary>Sets the value, for example 60 done of 144.</summary>
    Public Sub SetProgress(done As Decimal, total As Decimal, Optional animate As Boolean = True)
        _target = If(total <= 0, 0.0, Math.Max(0.0, Math.Min(1.0, CDbl(done / total))))
        AccessibleDescription = _target.ToString("0%", Globalization.CultureInfo.InvariantCulture)
        If animate AndAlso SystemInformation.UIEffectsEnabled Then
            _timer.Start()
        Else
            _timer.Stop()
            _shown = _target
        End If
        Invalidate()
    End Sub

    Private Sub MoveCloser(sender As Object, e As EventArgs)
        _shown += (_target - _shown) * 0.15
        If Math.Abs(_target - _shown) < 0.002 Then
            _shown = _target
            _timer.Stop()
        End If
        Invalidate()
    End Sub

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        e.Graphics.Clear(If(Parent Is Nothing, Theme.Surface, Parent.BackColor))
        Draw.Progress(e.Graphics, ClientRectangle, _shown)
    End Sub

    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing Then _timer.Dispose()
        MyBase.Dispose(disposing)
    End Sub
End Class
