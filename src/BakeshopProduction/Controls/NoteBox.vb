Imports System.Collections.Generic
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Windows.Forms

Public Enum NoteKind
    Info
    Good
    Warning
    Bad
End Enum

''' <summary>A tinted box with an icon and one or two sentences. Words between ** are bold. It grows with its text.</summary>
Public Class NoteBox
    Inherits Control

    Private _kind As NoteKind
    Private _words As New List(Of Tuple(Of String, Boolean))

    Public Sub New()
        SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
        SetStyle(ControlStyles.Selectable, False)
        AutoSize = True
        Size = New Size(300, 44)
        AccessibleRole = AccessibleRole.StaticText
    End Sub

    ''' <summary>Empty text hides the box.</summary>
    Public Sub SetNote(kind As NoteKind, text As String)
        _kind = kind
        _words = New List(Of Tuple(Of String, Boolean))
        Dim parts = If(text, "").Split({"**"}, StringSplitOptions.None)
        For i = 0 To parts.Length - 1
            For Each word In parts(i).Split({" "c}, StringSplitOptions.RemoveEmptyEntries)
                ' A full stop straight after bold words belongs to the word before it
                Dim isJoined = i > 0 AndAlso _words.Count > 0 AndAlso word.Length = 1 AndAlso Char.IsPunctuation(word(0))
                _words.Add(Tuple.Create(If(isJoined, ChrW(1), "") & word, i Mod 2 = 1))
            Next
        Next
        AccessibleName = String.Join("", parts)
        Visible = _words.Count > 0
        If Parent IsNot Nothing Then Parent.PerformLayout(Me, NameOf(Text))
        Invalidate()
    End Sub

    ''' <summary>The parent asks for this when it places its parts, so the height always fits the text.</summary>
    Public Overrides Function GetPreferredSize(proposedSize As Size) As Size
        Dim wide = If(proposedSize.Width > Theme.Px(100) AndAlso proposedSize.Width < 10000, proposedSize.Width, Width)
        Return New Size(wide, If(_words Is Nothing, 0, Flow(Nothing, wide)) + Theme.Px(24))
    End Function

    ' Places the words line by line. Without a Graphics it only measures. Returns the height of the text.
    Private Function Flow(g As Graphics, wide As Integer) As Integer
        Dim left = Theme.Px(44), right = wide - Theme.Px(14)
        Dim line = Theme.Px(20), space = Theme.Px(4)
        Dim x = left, y = Theme.Px(12)
        For Each word In _words
            Dim font = If(word.Item2, Theme.BodyStrongFont, Theme.BodyFont)
            Dim isJoined = word.Item1.StartsWith(ChrW(1), StringComparison.Ordinal)
            Dim text = If(isJoined, word.Item1.Substring(1), word.Item1)
            Dim width = Draw.Measure(text, font).Width
            If isJoined Then x -= space
            If x > left AndAlso x + width > right Then
                x = left
                y += line
            End If
            If g IsNot Nothing Then TextRenderer.DrawText(g, text, font, New Point(x, y), Theme.Text, TextFormatFlags.NoPadding Or TextFormatFlags.NoPrefix)
            x += width + space
        Next
        Return y + line - Theme.Px(12)
    End Function

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        Dim g = e.Graphics
        g.Clear(If(Parent Is Nothing, Theme.Back, Parent.BackColor))
        Dim back, ink As Color
        Dim glyph = Icons.Warning
        Select Case _kind
            Case NoteKind.Good : back = Theme.CompletedBack : ink = Theme.CompletedText : glyph = Icons.Check
            Case NoteKind.Warning : back = Theme.ExpiringBack : ink = Theme.ExpiringText
            Case NoteKind.Bad : back = Theme.CancelledBack : ink = Theme.CancelledText
            Case Else : back = Theme.Selected : ink = Theme.AccentText : glyph = Icons.Info
        End Select
        g.SmoothingMode = SmoothingMode.AntiAlias
        Using path = Draw.RoundedPath(New RectangleF(0, 0, Width - 1, Height - 1), Theme.Px(Theme.PanelRadius)), brush As New SolidBrush(back)
            g.FillPath(brush, path)
        End Using
        TextRenderer.DrawText(g, glyph, Theme.IconFont, New Rectangle(Theme.Px(16), Theme.Px(12), Theme.Px(20), Theme.Px(20)), ink, Draw.OneLine)
        Flow(g, Width)
    End Sub
End Class
