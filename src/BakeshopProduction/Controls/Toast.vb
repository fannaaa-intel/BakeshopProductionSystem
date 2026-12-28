Imports System.Collections.Generic
Imports System.Drawing
Imports System.Linq
Imports System.Runtime.InteropServices
Imports System.Windows.Forms

Public Enum ToastKind
    Success
    Info
    [Error]
End Enum

''' <summary>A short message at the bottom right of a window. Closes after 4 seconds, or when clicked. Never takes the focus.</summary>
Public NotInheritable Class Toast
    Inherits Form

    Private Const ShowMs As Integer = 4000
    Private Shared ReadOnly Open As New List(Of Toast)

    Private ReadOnly _anchor As Form
    Private ReadOnly _kind As ToastKind
    Private ReadOnly _message As String
    Private ReadOnly _timer As New Timer With {.Interval = 15}
    Private ReadOnly _start As Date = Date.UtcNow
    Private _textBounds As Rectangle

    ''' <summary>Shows a message on the window that holds this control.</summary>
    Public Overloads Shared Sub Show(anchor As Control, kind As ToastKind, message As String)
        Dim window = anchor?.FindForm()
        If window Is Nothing OrElse window.IsDisposed Then Return
        Dim item As New Toast(window, kind, message)
        Open.Add(item)
        Arrange(window)
        item.Show(window)
    End Sub

    Private Sub New(anchor As Form, kind As ToastKind, message As String)
        _anchor = anchor
        _kind = kind
        _message = message
        SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer, True)
        AutoScaleMode = AutoScaleMode.None
        FormBorderStyle = FormBorderStyle.None
        ShowInTaskbar = False
        StartPosition = FormStartPosition.Manual
        BackColor = Theme.Surface
        Opacity = 0
        AccessibleRole = AccessibleRole.Alert
        AccessibleName = message
        Text = message

        Dim maxText = Theme.Px(320)
        Dim measured = TextRenderer.MeasureText(message, Theme.BodyFont, New Size(maxText, 0), TextFormatFlags.WordBreak Or TextFormatFlags.NoPrefix)
        Dim textLeft = Theme.Px(48)
        Dim boxHeight = Math.Max(Theme.Px(52), measured.Height + Theme.Px(28))
        _textBounds = New Rectangle(textLeft, (boxHeight - measured.Height) \ 2, Math.Min(measured.Width, maxText) + Theme.Px(4), measured.Height)
        ClientSize = New Size(_textBounds.Right + Theme.Px(20), boxHeight)

        AddHandler _timer.Tick, AddressOf Animate
        AddHandler Click, Sub() Close()
        AddHandler anchor.LocationChanged, AddressOf AnchorMoved
        AddHandler anchor.SizeChanged, AddressOf AnchorMoved
    End Sub

    Protected Overrides ReadOnly Property ShowWithoutActivation As Boolean = True

    Protected Overrides ReadOnly Property CreateParams As CreateParams
        Get
            Const NoActivate = &H8000000, ToolWindow = &H80, DropShadow = &H20000
            Dim p = MyBase.CreateParams
            p.ExStyle = p.ExStyle Or NoActivate Or ToolWindow
            p.ClassStyle = p.ClassStyle Or DropShadow
            Return p
        End Get
    End Property

    Protected Overrides Sub OnHandleCreated(e As EventArgs)
        MyBase.OnHandleCreated(e)
        ' Windows 11 rounds the corners itself. On Windows 10 the call fails and we cut them.
        Dim round = 2
        If NativeMethods.DwmSetWindowAttribute(Handle, 33, round, 4) <> 0 Then
            Using path = Draw.RoundedPath(New RectangleF(0, 0, Width, Height), Theme.Px(Theme.PanelRadius))
                Region = New Region(path)
            End Using
        End If
        _timer.Start()
    End Sub

    Private Sub Animate(sender As Object, e As EventArgs)
        Dim passed = (Date.UtcNow - _start).TotalMilliseconds
        If passed >= ShowMs Then
            Close()
        ElseIf passed < 180 Then
            Opacity = passed / 180
        ElseIf passed > ShowMs - 250 Then
            Opacity = (ShowMs - passed) / 250
        ElseIf Opacity < 1 Then
            Opacity = 1
        End If
    End Sub

    Private Sub AnchorMoved(sender As Object, e As EventArgs)
        Arrange(_anchor)
    End Sub

    ' The newest message is at the bottom, older ones move up
    Private Shared Sub Arrange(window As Form)
        If window.WindowState = FormWindowState.Minimized Then Return
        Dim corner = window.PointToScreen(New Point(window.ClientSize.Width, window.ClientSize.Height))
        Dim bottom = corner.Y - Theme.Px(Theme.PagePadding)
        For Each item In Open.Where(Function(t) t._anchor Is window).Reverse()
            item.Location = New Point(corner.X - Theme.Px(Theme.PagePadding) - item.Width, bottom - item.Height)
            bottom = item.Top - Theme.Px(8)
        Next
    End Sub

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        Dim g = e.Graphics
        Dim ink = If(_kind = ToastKind.Success, Theme.GoodText, If(_kind = ToastKind.Error, Theme.BadText, Theme.Accent))
        Dim glyph = If(_kind = ToastKind.Success, Icons.Check, If(_kind = ToastKind.Error, Icons.Warning, Icons.Info))
        g.Clear(If(_kind = ToastKind.Error, Theme.BadBack, Theme.Surface))
        ' The icon in a round spot of its own colour
        Dim spot = Theme.Px(28)
        Dim place As New Rectangle(Theme.Px(13), (Height - spot) \ 2, spot, spot)
        g.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias
        Using brush As New SolidBrush(If(_kind = ToastKind.Success, Theme.CompletedBack, If(_kind = ToastKind.Error, Theme.CancelledBack, Theme.Selected)))
            g.FillEllipse(brush, place)
        End Using
        TextRenderer.DrawText(g, glyph, Theme.IconFont, place, ink, Draw.OneLine Or TextFormatFlags.HorizontalCenter)
        TextRenderer.DrawText(g, _message, Theme.BodyFont, _textBounds, Theme.Text, TextFormatFlags.WordBreak Or TextFormatFlags.NoPrefix)
    End Sub

    Protected Overrides Sub OnFormClosed(e As FormClosedEventArgs)
        _timer.Stop()
        Open.Remove(Me)
        RemoveHandler _anchor.LocationChanged, AddressOf AnchorMoved
        RemoveHandler _anchor.SizeChanged, AddressOf AnchorMoved
        If Not _anchor.IsDisposed Then Arrange(_anchor)
        MyBase.OnFormClosed(e)
    End Sub

    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing Then _timer.Dispose()
        MyBase.Dispose(disposing)
    End Sub

    Private NotInheritable Class NativeMethods
        Private Sub New()
        End Sub

        <DllImport("dwmapi.dll")>
        Friend Shared Function DwmSetWindowAttribute(window As IntPtr, attribute As Integer, ByRef value As Integer, size As Integer) As Integer
        End Function
    End Class
End Class
