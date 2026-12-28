Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Linq
Imports System.Windows.Forms

''' <summary>Name, role and initials at the top right. Opens the user menu.</summary>
Public Class UserMenuButton
    Inherits Button

    Private ReadOnly _role As String
    Private ReadOnly _initials As String
    Private _hover As Boolean

    Public Sub New(fullName As String, role As String)
        SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
        Text = fullName
        _role = role
        Dim words = fullName.Split({" "c}, StringSplitOptions.RemoveEmptyEntries)
        _initials = String.Concat(words.Take(1).Concat(words.Skip(1).Reverse().Take(1)).Select(Function(w) w.Substring(0, 1))).ToUpperInvariant()
        AccessibleName = $"{fullName}, {role}. User menu"
        Cursor = Cursors.Hand
        UseMnemonic = False
    End Sub

    ''' <summary>Wide enough for the name, at 100% scaling.</summary>
    Public Function WantedWidth() As Integer
        Dim words = Math.Max(Draw.Measure(Text, Theme.BodyStrongFont).Width, Draw.Measure(_role, Theme.SmallFont).Width)
        Return Math.Min(320, CInt(words / Theme.ScaleFactor) + 96)
    End Function

    Protected Overrides Sub OnMouseEnter(e As EventArgs)
        _hover = True
        MyBase.OnMouseEnter(e)
        Invalidate()
    End Sub

    Protected Overrides Sub OnMouseLeave(e As EventArgs)
        _hover = False
        MyBase.OnMouseLeave(e)
        Invalidate()
    End Sub

    Protected Overrides Sub OnPaint(pevent As PaintEventArgs)
        Dim g = pevent.Graphics
        g.Clear(Theme.Bar)
        g.SmoothingMode = SmoothingMode.AntiAlias
        Dim focus = Focused AndAlso ShowFocusCues
        If _hover OrElse focus Then
            Using path = Draw.RoundedPath(New RectangleF(1, 1, Width - 3, Height - 3), Theme.Px(Theme.ButtonRadius)),
                  brush As New SolidBrush(If(_hover, Theme.Back, Theme.Bar)), pen As New Pen(Theme.Accent, Theme.Px(2))
                g.FillPath(brush, path)
                If focus Then g.DrawPath(pen, path)
            End Using
        End If

        Dim chevron As New Rectangle(Width - Theme.Px(26), 0, Theme.Px(16), Height)
        TextRenderer.DrawText(g, Icons.ChevronDown, Theme.WindowIconFont, chevron, Theme.BarMuted, Draw.OneLine Or TextFormatFlags.HorizontalCenter)
        Dim size = Theme.Px(36)
        Dim circle As New Rectangle(chevron.Left - Theme.Px(8) - size, (Height - size) \ 2, size, size)
        Using path As New GraphicsPath()
            path.AddEllipse(circle)
            Draw.Fade(g, path, circle, Theme.AccentLight, Theme.Accent)
        End Using
        TextRenderer.DrawText(g, _initials, Theme.SmallStrongFont, circle, Theme.OnAccent, Draw.OneLine Or TextFormatFlags.HorizontalCenter)

        Dim textRight = circle.Left - Theme.Px(10)
        Dim half = Height \ 2
        Dim left = Theme.Px(8)
        TextRenderer.DrawText(g, Text, Theme.BodyStrongFont, New Rectangle(left, half - Theme.Px(20), textRight - left, Theme.Px(20)), Theme.BarText, Draw.OneLine Or TextFormatFlags.Right)
        TextRenderer.DrawText(g, _role, Theme.SmallFont, New Rectangle(left, half, textRight - left, Theme.Px(18)), Theme.BarMuted, Draw.OneLine Or TextFormatFlags.Right)
    End Sub
End Class

''' <summary>Gives Windows menus the look of the app.</summary>
Public Class AppMenuRenderer
    Inherits ToolStripProfessionalRenderer

    Protected Overrides Sub OnRenderToolStripBackground(e As ToolStripRenderEventArgs)
        e.Graphics.Clear(Theme.Surface)
    End Sub

    Protected Overrides Sub OnRenderImageMargin(e As ToolStripRenderEventArgs)
    End Sub

    Protected Overrides Sub OnRenderToolStripBorder(e As ToolStripRenderEventArgs)
        Using pen As New Pen(Theme.Line)
            e.Graphics.DrawRectangle(pen, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1)
        End Using
    End Sub

    Protected Overrides Sub OnRenderMenuItemBackground(e As ToolStripItemRenderEventArgs)
        If Not e.Item.Selected Then Return
        Using brush As New SolidBrush(Theme.Head)
            e.Graphics.FillRectangle(brush, New Rectangle(Point.Empty, e.Item.Size))
        End Using
    End Sub

    Protected Overrides Sub OnRenderItemText(e As ToolStripItemTextRenderEventArgs)
        Dim glyph = TryCast(e.Item.Tag, String)
        TextRenderer.DrawText(e.Graphics, glyph, Theme.IconFont, New Rectangle(Theme.Px(12), 0, Theme.Px(20), e.Item.Height), Theme.Muted, Draw.OneLine)
        TextRenderer.DrawText(e.Graphics, e.Text, Theme.BodyFont, New Rectangle(Theme.Px(40), 0, e.Item.Width - Theme.Px(44), e.Item.Height), Theme.Text, Draw.OneLine)
    End Sub
End Class
