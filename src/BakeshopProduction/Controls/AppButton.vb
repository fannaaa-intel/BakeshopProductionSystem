Imports System.ComponentModel
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Windows.Forms

Public Enum ButtonKind
    ''' <summary>The next step. One per area.</summary>
    Primary
    Secondary
    ''' <summary>Cancels or removes something.</summary>
    Danger
End Enum

''' <summary>Button with round corners, an optional icon, and hover, pressed, focused, disabled and working states.</summary>
Public Class AppButton
    Inherits Button

    Private ReadOnly _spinner As New Timer With {.Interval = 40}
    Private _kind As ButtonKind = ButtonKind.Secondary
    Private _icon As String = ""
    Private _working As Boolean
    Private _hover As Boolean
    Private _pressed As Boolean
    Private _angle As Single

    Public Sub New()
        SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or
                 ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
        Font = Theme.BodyStrongFont
        Size = New Size(120, Theme.ControlHeight)
        Cursor = Cursors.Hand
        AddHandler _spinner.Tick,
            Sub()
                _angle = (_angle + 15) Mod 360
                Invalidate()
            End Sub
    End Sub

    <DefaultValue(ButtonKind.Secondary)>
    Public Property Kind As ButtonKind
        Get
            Return _kind
        End Get
        Set(value As ButtonKind)
            _kind = value
            Invalidate()
        End Set
    End Property

    ''' <summary>One of the characters in Icons, or empty.</summary>
    <DefaultValue("")>
    Public Property Icon As String
        Get
            Return _icon
        End Get
        Set(value As String)
            _icon = If(value, "")
            PerformLayout()
            Invalidate()
        End Set
    End Property

    ''' <summary>No border and no fill until the mouse is over it, for small icon buttons.</summary>
    <DefaultValue(False)>
    Public Property IsQuiet As Boolean

    ''' <summary>True while waiting for an answer: shows a turning circle and ignores clicks.</summary>
    <DefaultValue(False)>
    Public Property Working As Boolean
        Get
            Return _working
        End Get
        Set(value As Boolean)
            _working = value
            _spinner.Enabled = value
            Cursor = If(value, Cursors.Default, Cursors.Hand)
            AccessibleDescription = If(value, "Working", "")
            Invalidate()
        End Set
    End Property

#If DEBUG Then
    Public Enum LookState
        Live
        Hover
        Pressed
        Focused
    End Enum

    ''' <summary>For the control gallery only: shows one state without the mouse.</summary>
    <DefaultValue(LookState.Live)>
    Public Property PreviewLook As LookState = LookState.Live
#End If

    Public Overrides Function GetPreferredSize(proposedSize As Size) As Size
        Dim width = Draw.Measure(Text, Font).Width + Theme.Px(32)
        If _icon <> "" Then width += Theme.Px(24)
        Return New Size(width, Theme.Px(Theme.ControlHeight))
    End Function

    Protected Overrides Sub OnClick(e As EventArgs)
        If _working Then Return
        MyBase.OnClick(e)
    End Sub

    Protected Overrides Sub OnMouseEnter(e As EventArgs)
        _hover = True
        MyBase.OnMouseEnter(e)
        Invalidate()
    End Sub

    Protected Overrides Sub OnMouseLeave(e As EventArgs)
        _hover = False
        _pressed = False
        MyBase.OnMouseLeave(e)
        Invalidate()
    End Sub

    Protected Overrides Sub OnMouseDown(mevent As MouseEventArgs)
        _pressed = mevent.Button = MouseButtons.Left
        MyBase.OnMouseDown(mevent)
        Invalidate()
    End Sub

    Protected Overrides Sub OnMouseUp(mevent As MouseEventArgs)
        _pressed = False
        MyBase.OnMouseUp(mevent)
        Invalidate()
    End Sub

    Protected Overrides Sub OnEnabledChanged(e As EventArgs)
        If Not Enabled Then
            _hover = False
            _pressed = False
        End If
        MyBase.OnEnabledChanged(e)
        Invalidate()
    End Sub

    Protected Overrides Sub OnPaint(pevent As PaintEventArgs)
        Dim g = pevent.Graphics
        Dim hover = _hover AndAlso Not _working
        Dim pressed = _pressed AndAlso Not _working
        Dim focus = Focused AndAlso ShowFocusCues
#If DEBUG Then
        If PreviewLook <> LookState.Live Then
            hover = PreviewLook = LookState.Hover
            pressed = PreviewLook = LookState.Pressed
            focus = PreviewLook = LookState.Focused
        End If
#End If

        Dim fill, border, ink As Color
        If Not Enabled Then
            fill = Theme.Back
            border = Theme.Line
            ink = Theme.DisabledText
        ElseIf _kind = ButtonKind.Primary Then
            fill = If(pressed, Theme.AccentPressed, If(hover, Theme.AccentHover, Theme.Accent))
            border = fill
            ink = Theme.OnAccent
        Else
            fill = If(pressed, Theme.Selected, If(hover, Theme.Head, Theme.Surface))
            border = Theme.Line
            ink = If(_kind = ButtonKind.Danger, Theme.BadText, Theme.Text)
            If IsQuiet Then border = fill
        End If

        g.Clear(If(Parent Is Nothing, Theme.Back, Parent.BackColor))
        Draw.Box(g, ClientRectangle, Theme.Px(Theme.ButtonRadius), fill, border)
        If Enabled AndAlso _kind = ButtonKind.Primary AndAlso Not pressed Then
            ' Lighter at the top, so the next step stands out on a white page
            g.SmoothingMode = SmoothingMode.AntiAlias
            Using path = Draw.RoundedPath(New RectangleF(0.5F, 0.5F, Width - 1, Height - 1), Theme.Px(Theme.ButtonRadius))
                Draw.Fade(g, path, ClientRectangle, If(hover, Theme.Accent, Theme.AccentLight), fill)
            End Using
        End If
        If focus Then DrawFocus(g, If(_kind = ButtonKind.Primary, Theme.OnAccent, Theme.Accent))

        ' Icon (or the turning circle) and text, centred together
        ' The circle is a little smaller, so it fits beside the text without making the button wider
        Dim iconSize = Theme.Px(If(_working, 14, 16))
        Dim gap = Theme.Px(If(_working, 6, 8))
        Dim textWidth = Draw.Measure(Text, Font).Width
        Dim hasIcon = _working OrElse _icon <> ""
        Dim total = textWidth + If(hasIcon, iconSize + gap, 0)
        Dim x = Math.Max(Theme.Px(4), (Width - total) \ 2)
        If _working Then
            DrawSpinner(g, New Rectangle(x, (Height - iconSize) \ 2, iconSize, iconSize), ink)
        ElseIf _icon <> "" Then
            TextRenderer.DrawText(g, _icon, Theme.IconFont, New Rectangle(x, 0, iconSize, Height), ink,
                Draw.OneLine Or TextFormatFlags.HorizontalCenter)
        End If
        If hasIcon Then x += iconSize + gap
        TextRenderer.DrawText(g, Text, Font, New Rectangle(x, 0, Math.Min(textWidth, Width - x), Height), ink, Draw.OneLine)
    End Sub

    Private Sub DrawFocus(g As Graphics, ink As Color)
        g.SmoothingMode = SmoothingMode.AntiAlias
        Dim inset = Theme.Px(3)
        Using path = Draw.RoundedPath(New RectangleF(inset, inset, Width - inset * 2 - 1, Height - inset * 2 - 1), Theme.Px(4)),
              pen As New Pen(ink, Theme.Px(2))
            g.DrawPath(pen, path)
        End Using
    End Sub

    Private Sub DrawSpinner(g As Graphics, bounds As Rectangle, ink As Color)
        g.SmoothingMode = SmoothingMode.AntiAlias
        bounds.Inflate(-Theme.Px(1), -Theme.Px(1))
        Using faint As New Pen(Color.FromArgb(70, ink), Theme.Px(2)), strong As New Pen(ink, Theme.Px(2))
            g.DrawEllipse(faint, bounds)
            g.DrawArc(strong, bounds, _angle, 100)
        End Using
    End Sub

    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing Then _spinner.Dispose()
        MyBase.Dispose(disposing)
    End Sub
End Class
