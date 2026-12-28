Imports System.Collections.Generic
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Linq
Imports System.Windows.Forms

''' <summary>A row of round choices, one of them chosen, each with an optional live count.</summary>
Public Class FilterChips
    Inherits FlowLayoutPanel

    Private _chosen As String = ""

    Public Event ChosenChanged As EventHandler

    Public Sub New()
        WrapContents = False
        AutoSize = True
        AutoSizeMode = AutoSizeMode.GrowAndShrink
        Margin = New Padding(0)
        AccessibleRole = AccessibleRole.Grouping
    End Sub

    Public Sub AddChip(key As String, text As String)
        Dim chip As New Chip(key, text)
        AddHandler chip.Click, Sub() Choose(key)
        Controls.Add(chip)
        If Controls.Count = 1 Then Choose(key)
    End Sub

    Public ReadOnly Property Keys As IEnumerable(Of String)
        Get
            Return Controls.OfType(Of Chip)().Select(Function(c) c.Key)
        End Get
    End Property

    Public ReadOnly Property Chosen As String
        Get
            Return _chosen
        End Get
    End Property

    Public Sub Choose(key As String)
        If key = _chosen AndAlso Controls.OfType(Of Chip)().Any(Function(c) c.IsChosen) Then Return
        _chosen = key
        For Each chip In Controls.OfType(Of Chip)()
            chip.IsChosen = chip.Key = key
        Next
        RaiseEvent ChosenChanged(Me, EventArgs.Empty)
    End Sub

    Public Sub SetCount(key As String, count As Integer)
        Controls.OfType(Of Chip)().First(Function(c) c.Key = key).SetCount(count)
    End Sub

    Private NotInheritable Class Chip
        Inherits Button

        Friend ReadOnly Key As String
        Private _isChosen As Boolean
        Private _hover As Boolean
        Private _count As String = ""

        Friend Sub New(key As String, text As String)
            SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
            Me.Key = key
            Me.Text = text
            AccessibleName = text
            AccessibleRole = AccessibleRole.RadioButton
            Margin = New Padding(0, 0, 8, 0)
            AutoSize = True
            Cursor = Cursors.Hand
        End Sub

        Friend Property IsChosen As Boolean
            Get
                Return _isChosen
            End Get
            Set(value As Boolean)
                _isChosen = value
                AccessibleDescription = If(value, "Chosen", "")
                Invalidate()
            End Set
        End Property

        Friend Sub SetCount(count As Integer)
            Dim words = count.ToString("#,0", Globalization.CultureInfo.InvariantCulture)
            If words = _count Then Return
            _count = words
            AccessibleName = $"{Text}, {words}"
            Size = GetPreferredSize(Size.Empty)
            Invalidate()
        End Sub

        Public Overrides Function GetPreferredSize(proposedSize As Size) As Size
            ' The width of the bold text, so choosing one does not move the others
            Dim width = Draw.Measure(Text, Theme.BodyStrongFont).Width + Theme.Px(28)
            If _count <> "" Then width += Draw.Measure(_count, Theme.SmallFont).Width + Theme.Px(8)
            Return New Size(width, Theme.Px(Theme.ControlHeight))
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
            g.Clear(Parent.BackColor)
            g.SmoothingMode = SmoothingMode.AntiAlias
            Dim fill = If(_isChosen, Theme.Accent, If(_hover, Theme.Selected, Theme.Surface))
            Using path = Draw.RoundedPath(New RectangleF(0.5F, 0.5F, Width - 2, Height - 2), Height / 2.0F), brush As New SolidBrush(fill), edge As New Pen(Theme.Line)
                If _isChosen Then
                    Draw.Fade(g, path, ClientRectangle, Theme.AccentLight, Theme.Accent)
                Else
                    g.FillPath(brush, path)
                    g.DrawPath(edge, path)
                End If
            End Using
            If Focused AndAlso ShowFocusCues Then
                Using path = Draw.RoundedPath(New RectangleF(3, 3, Width - 7, Height - 7), Height / 2.0F), pen As New Pen(If(_isChosen, Theme.OnAccent, Theme.Accent), Theme.Px(2))
                    g.DrawPath(pen, path)
                End Using
            End If
            Dim ink = If(_isChosen, Theme.OnAccent, Theme.Text)
            Dim font = If(_isChosen, Theme.BodyStrongFont, Theme.BodyFont)
            Dim textWidth = Draw.Measure(Text, Theme.BodyStrongFont).Width
            TextRenderer.DrawText(g, Text, font, New Rectangle(Theme.Px(14), 0, textWidth + 2, Height), ink, Draw.OneLine)
            If _count <> "" Then
                TextRenderer.DrawText(g, _count, Theme.SmallFont, New Rectangle(Theme.Px(14) + textWidth + Theme.Px(8), 0, Width, Height),
                    If(_isChosen, Theme.OnAccent, Theme.Muted), Draw.OneLine)
            End If
        End Sub
    End Class
End Class
