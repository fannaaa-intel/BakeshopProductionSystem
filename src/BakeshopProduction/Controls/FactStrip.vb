Imports System.Collections.Generic
Imports System.Drawing
Imports System.Linq
Imports System.Windows.Forms

''' <summary>A few figures next to each other: a large number with a small word below it.</summary>
Public Class FactStrip
    Inherits Control

    Private _facts As New List(Of KeyValuePair(Of String, String))

    Public Sub New()
        SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
        SetStyle(ControlStyles.Selectable, False)
        Size = New Size(280, 50)
        AccessibleRole = AccessibleRole.StaticText
    End Sub

    ''' <summary>Word, number, word, number, and so on.</summary>
    Public Sub SetFacts(ParamArray wordsAndNumbers As String())
        _facts = Enumerable.Range(0, wordsAndNumbers.Length \ 2).
            Select(Function(i) New KeyValuePair(Of String, String)(wordsAndNumbers(i * 2), wordsAndNumbers(i * 2 + 1))).ToList()
        AccessibleName = String.Join(", ", _facts.Select(Function(f) $"{f.Key} {f.Value}"))
        Invalidate()
    End Sub

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        e.Graphics.Clear(If(Parent Is Nothing, Theme.Surface, Parent.BackColor))
        If _facts.Count = 0 Then Return
        Dim part = Width / _facts.Count
        Dim middle = Theme.Px(28)
        For i = 0 To _facts.Count - 1
            Dim x = CInt(i * part), w = CInt(part) - Theme.Px(4)
            TextRenderer.DrawText(e.Graphics, _facts(i).Value, Theme.PanelTitleFont, New Rectangle(x, 0, w, middle), Theme.Text, Draw.OneLine)
            TextRenderer.DrawText(e.Graphics, _facts(i).Key, Theme.SmallFont, New Rectangle(x, middle, w, Theme.Px(18)), Theme.Muted, Draw.OneLine)
        Next
    End Sub
End Class

''' <summary>One very large number, the main thing in its panel.</summary>
Public Class BigNumber
    Inherits Control

    Private ReadOnly _ink As Color

    Public Sub New(text As String, ink As Color)
        SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
        SetStyle(ControlStyles.Selectable, False)
        _ink = ink
        Me.Text = text
        Size = New Size(200, 54)
        AccessibleRole = AccessibleRole.StaticText
    End Sub

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        e.Graphics.Clear(If(Parent Is Nothing, Theme.Surface, Parent.BackColor))
        TextRenderer.DrawText(e.Graphics, Text, Theme.LargeNumberFont, ClientRectangle, _ink, Draw.OneLine)
    End Sub
End Class
