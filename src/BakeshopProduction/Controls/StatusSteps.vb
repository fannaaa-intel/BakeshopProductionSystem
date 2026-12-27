Imports System.Collections.Generic
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Linq
Imports System.Windows.Forms

Public Enum StepState
    Done
    Current
    Waiting
    Stopped
End Enum

Public Class StatusStep
    Public Property Title As String = ""
    ''' <summary>When and who, or the reason. One line each.</summary>
    Public Property Details As New List(Of String)
    Public Property State As StepState = StepState.Waiting
End Class

''' <summary>The steps of one production from top to bottom, with who and when.</summary>
Public Class StatusSteps
    Inherits Control

    Private _steps As New List(Of StatusStep)

    Public Sub New()
        SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or
                 ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
        SetStyle(ControlStyles.Selectable, False)
        Size = New Size(270, 160)
        AccessibleRole = AccessibleRole.StaticText
    End Sub

    Public Sub SetSteps(steps As IEnumerable(Of StatusStep))
        _steps = steps.ToList()
        AccessibleName = String.Join(". ", _steps.Select(Function(s) s.Title & " " & String.Join(" ", s.Details)))
        Height = GetPreferredSize(Size.Empty).Height
        Invalidate()
    End Sub

    Public Overrides Function GetPreferredSize(proposedSize As Size) As Size
        Dim total = 0
        For i = 0 To _steps.Count - 1
            total += StepHeight(_steps(i), i = _steps.Count - 1)
        Next
        Return New Size(Width, Math.Max(total, 1))
    End Function

    Private Shared Function StepHeight(item As StatusStep, isLast As Boolean) As Integer
        Return Theme.Px(24) + item.Details.Count * Theme.Px(19) + If(isLast, 0, Theme.Px(12))
    End Function

    ' The size is already in real pixels, so the form must not scale it a second time
    Protected Overrides Sub ScaleControl(factor As SizeF, specified As BoundsSpecified)
        MyBase.ScaleControl(factor, specified)
        Height = GetPreferredSize(Size.Empty).Height
    End Sub

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        Dim g = e.Graphics
        g.Clear(If(Parent Is Nothing, Theme.Surface, Parent.BackColor))
        g.SmoothingMode = SmoothingMode.AntiAlias
        Dim dot = Theme.Px(22)
        Dim left = dot + Theme.Px(12)
        Dim y = 0
        For i = 0 To _steps.Count - 1
            Dim item = _steps(i)
            Dim isLast = i = _steps.Count - 1
            Dim stepSize = StepHeight(item, isLast)
            If Not isLast Then
                Using pen As New Pen(If(item.State = StepState.Done, Theme.Accent, Theme.Line), Theme.Px(2))
                    g.DrawLine(pen, dot \ 2, y + dot + Theme.Px(3), dot \ 2, y + stepSize - Theme.Px(3))
                End Using
            End If
            DrawDot(g, New Rectangle(0, y, dot, dot), item.State)

            Dim waiting = item.State = StepState.Waiting
            TextRenderer.DrawText(g, item.Title, Theme.BodyStrongFont, New Rectangle(left, y, Width - left, dot),
                If(waiting, Theme.Muted, Theme.Text), Draw.OneLine)
            Dim lineTop = y + Theme.Px(24)
            For Each detail In item.Details
                TextRenderer.DrawText(g, detail, Theme.SmallFont, New Rectangle(left, lineTop, Width - left, Theme.Px(19)),
                    Theme.Muted, Draw.OneLine)
                lineTop += Theme.Px(19)
            Next
            y += stepSize
        Next
    End Sub

    Private Shared Sub DrawDot(g As Graphics, bounds As Rectangle, state As StepState)
        Dim fill, border, ink As Color
        Dim glyph = ""
        Select Case state
            Case StepState.Done
                fill = Theme.Accent : border = Theme.Accent : ink = Theme.OnAccent : glyph = Icons.Check
            Case StepState.Current
                fill = Theme.Surface : border = Theme.Accent : ink = Theme.Accent
            Case StepState.Stopped
                fill = Theme.CancelledBack : border = Theme.CancelledText : ink = Theme.CancelledText : glyph = Icons.Close
            Case Else
                fill = Theme.Surface : border = Theme.Line : ink = Theme.Line
        End Select
        Dim circle As New Rectangle(bounds.X + 1, bounds.Y + 1, bounds.Width - 3, bounds.Height - 3)
        Using brush As New SolidBrush(fill), pen As New Pen(border, Theme.Px(2))
            g.FillEllipse(brush, circle)
            g.DrawEllipse(pen, circle)
        End Using
        If state = StepState.Current Then
            circle.Inflate(-Theme.Px(5), -Theme.Px(5))
            Using brush As New SolidBrush(ink)
                g.FillEllipse(brush, circle)
            End Using
        ElseIf glyph <> "" Then
            Using small As New Font(Theme.IconFont.FontFamily, 8.0F)
                TextRenderer.DrawText(g, glyph, small, bounds, ink, Draw.OneLine Or TextFormatFlags.HorizontalCenter)
            End Using
        End If
    End Sub
End Class
