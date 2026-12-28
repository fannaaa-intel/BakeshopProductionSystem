Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Windows.Forms

''' <summary>Drawing shared by the controls, so a pill or bar looks the same everywhere.</summary>
Public NotInheritable Class Draw
    Private Sub New()
    End Sub

    Public Const OneLine As TextFormatFlags = TextFormatFlags.SingleLine Or TextFormatFlags.VerticalCenter Or
        TextFormatFlags.EndEllipsis Or TextFormatFlags.NoPrefix Or TextFormatFlags.NoPadding

    ''' <summary>The full size of one line of text. (Measuring with EndEllipsis would give the shortened size.)</summary>
    Public Shared Function Measure(text As String, font As Font) As Size
        ' Without a Graphics, Windows Forms ignores NoPadding and the result is a few pixels too wide
        Using g = Graphics.FromHwnd(IntPtr.Zero)
            Return TextRenderer.MeasureText(g, text, font, New Size(Integer.MaxValue, Integer.MaxValue),
                TextFormatFlags.SingleLine Or TextFormatFlags.NoPrefix Or TextFormatFlags.NoPadding)
        End Using
    End Function

    Public Shared Function RoundedPath(bounds As RectangleF, radius As Single) As GraphicsPath
        Dim path As New GraphicsPath()
        Dim d = Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height))
        If d <= 0 Then
            path.AddRectangle(bounds)
            Return path
        End If
        path.AddArc(bounds.X, bounds.Y, d, d, 180, 90)
        path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90)
        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90)
        path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90)
        path.CloseFigure()
        Return path
    End Function

    ''' <summary>Fills a rounded box and draws its 1 px border inside the bounds.</summary>
    Public Shared Sub Box(g As Graphics, bounds As Rectangle, radius As Integer, fill As Color, border As Color)
        Dim old = g.SmoothingMode
        g.SmoothingMode = SmoothingMode.AntiAlias
        Dim inner As New RectangleF(bounds.X + 0.5F, bounds.Y + 0.5F, bounds.Width - 1, bounds.Height - 1)
        Using path = RoundedPath(inner, radius), brush As New SolidBrush(fill), pen As New Pen(border)
            g.FillPath(brush, path)
            g.DrawPath(pen, path)
        End Using
        g.SmoothingMode = old
    End Sub

    ''' <summary>A box to type in. The one in use has a strong blue edge.</summary>
    Public Shared Sub InputBox(g As Graphics, bounds As Rectangle, isInUse As Boolean)
        Box(g, bounds, Theme.Px(Theme.ButtonRadius), Theme.Surface, If(isInUse, Theme.Accent, Theme.InputLine))
        If Not isInUse Then Return
        Dim edge = Theme.Px(1)
        Box(g, New Rectangle(edge, edge, bounds.Width - edge * 2, bounds.Height - edge * 2), Theme.Px(Theme.ButtonRadius) - edge, Theme.Surface, Theme.Accent)
    End Sub

    Public Shared Function PillSize(text As String) As Size
        Dim textSize = Measure(text, Theme.SmallStrongFont)
        Return New Size(textSize.Width + Theme.Px(20), Theme.Px(23))
    End Function

    ''' <summary>A fully round status label.</summary>
    Public Shared Sub Pill(g As Graphics, bounds As Rectangle, text As String, colors As StatusColorPair)
        If colors.Back.A > 0 Then
            Dim old = g.SmoothingMode
            g.SmoothingMode = SmoothingMode.AntiAlias
            Using path = RoundedPath(New RectangleF(bounds.X, bounds.Y, bounds.Width - 1, bounds.Height - 1), bounds.Height / 2.0F),
                  brush As New SolidBrush(colors.Back)
                g.FillPath(brush, path)
            End Using
            g.SmoothingMode = old
        End If
        TextRenderer.DrawText(g, text, Theme.SmallStrongFont, bounds, colors.Text, OneLine Or TextFormatFlags.HorizontalCenter)
    End Sub

    ''' <summary>A progress bar. The share goes from 0 to 1.</summary>
    Public Shared Sub Progress(g As Graphics, bounds As Rectangle, share As Double)
        Dim old = g.SmoothingMode
        g.SmoothingMode = SmoothingMode.AntiAlias
        Dim full As New RectangleF(bounds.X, bounds.Y, bounds.Width - 1, bounds.Height - 1)
        Using path = RoundedPath(full, full.Height / 2), brush As New SolidBrush(Theme.Track)
            g.FillPath(brush, path)
        End Using
        Dim part = Math.Max(0.0, Math.Min(1.0, share))
        If part > 0 Then
            ' Never narrower than its round ends, so a small start is still visible
            Dim done As New RectangleF(full.X, full.Y, Math.Max(full.Height, CSng(full.Width * part)), full.Height)
            Using path = RoundedPath(done, done.Height / 2), brush As New SolidBrush(Theme.Accent)
                g.FillPath(brush, path)
            End Using
        End If
        g.SmoothingMode = old
    End Sub

    ' ---------- The thin scroll bar, the same in tables, lists and drop-downs ----------

    Private Shared Function SmallestThumb(track As Integer) As Integer
        Return Math.Min(track, Theme.Px(32))
    End Function

    ''' <summary>Where the thumb is, at the right side of the area. Empty if every row fits.</summary>
    Public Shared Function ScrollThumbBounds(area As Rectangle, firstRow As Integer, rowsThatFit As Integer, rowCount As Integer) As Rectangle
        Dim last = rowCount - rowsThatFit
        Dim track = area.Height - Theme.Px(8)
        If last <= 0 OrElse track < Theme.Px(16) Then Return Rectangle.Empty
        Dim size = Math.Max(SmallestThumb(track), CInt(track * CDbl(rowsThatFit) / rowCount))
        Dim y = area.Y + Theme.Px(4) + CInt((track - size) * Math.Max(0.0, Math.Min(1.0, firstRow / last)))
        Return New Rectangle(area.Right - Theme.Px(11), y, Theme.Px(8), size)
    End Function

    ''' <summary>The first row to show when the thumb is dragged with its top at this place.</summary>
    Public Shared Function RowAtThumb(top As Integer, area As Rectangle, thumbHeight As Integer, rowsThatFit As Integer, rowCount As Integer) As Integer
        Dim room = area.Height - Theme.Px(8) - thumbHeight
        If room <= 0 Then Return 0
        Return CInt(Math.Round((top - area.Y - Theme.Px(4)) / CDbl(room) * (rowCount - rowsThatFit)))
    End Function

    ''' <summary>Thin and light. Wider and darker under the mouse, blue while it is dragged.</summary>
    Public Shared Sub ScrollThumb(g As Graphics, bounds As Rectangle, isHot As Boolean, isDragged As Boolean)
        Dim shape As RectangleF = bounds
        If Not isHot AndAlso Not isDragged Then shape = New RectangleF(bounds.X + Theme.Px(3), bounds.Y, Theme.Px(4), bounds.Height)
        Dim old = g.SmoothingMode
        g.SmoothingMode = SmoothingMode.AntiAlias
        Using path = RoundedPath(shape, shape.Width / 2.0F), brush As New SolidBrush(If(isDragged, Theme.Accent, If(isHot, Theme.InputLine, Theme.ScrollThumb)))
            g.FillPath(brush, path)
        End Using
        g.SmoothingMode = old
    End Sub
End Class
