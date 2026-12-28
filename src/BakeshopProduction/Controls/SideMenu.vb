Imports System.Collections.Generic
Imports System.ComponentModel
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Linq
Imports System.Windows.Forms

''' <summary>One line in the side menu: icon, words and a live count. Works with the mouse and the keyboard.</summary>
Public Class SideMenuItem
    Inherits Button

    Private ReadOnly _icon As String
    Private _isCurrent As Boolean
    Private _hover As Boolean
    Private _count As Integer
    Private _countMeaning As String = ""
    Private _isNarrow As Boolean
    Private _isOpen As Boolean
    Private _hasLines As Boolean

    ''' <summary>The group this line belongs to, or Nothing.</summary>
    Friend ReadOnly Property Group As SideMenuItem

    Public Sub New(icon As String, text As String, Optional group As SideMenuItem = Nothing)
        SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
        _icon = icon
        Me.Text = text
        AccessibleName = text
        Me.Group = group
        Height = If(group Is Nothing, Theme.MenuItemHeight, Theme.MenuChildHeight)
        Margin = New Padding(0)
        Cursor = Cursors.Hand
        If group IsNot Nothing Then group._hasLines = True
    End Sub

    <DefaultValue(False)>
    Public Property IsCurrent As Boolean
        Get
            Return _isCurrent
        End Get
        Set(value As Boolean)
            _isCurrent = value
            Invalidate()
        End Set
    End Property

    ''' <summary>A group that shows its lines. Its number is then on the line it belongs to.</summary>
    Friend Property IsOpen As Boolean
        Get
            Return _isOpen
        End Get
        Set(value As Boolean)
            _isOpen = value
            Invalidate()
        End Set
    End Property

    ''' <summary>Only the icon, with a small number on it.</summary>
    Friend Property IsNarrow As Boolean
        Get
            Return _isNarrow
        End Get
        Set(value As Boolean)
            _isNarrow = value
            Invalidate()
        End Set
    End Property

    ''' <summary>The number at the right. 0 hides it.</summary>
    Public Sub SetCount(count As Integer, meaning As String)
        If count = _count AndAlso meaning = _countMeaning Then Return
        _count = count
        _countMeaning = meaning
        AccessibleName = If(count = 0, Text, $"{Text}, {count} {meaning}")
        Invalidate()
    End Sub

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

    ' The colour behind a line depends on its place in the menu
    Protected Overrides Sub OnLocationChanged(e As EventArgs)
        MyBase.OnLocationChanged(e)
        Invalidate()
    End Sub

    Protected Overrides Sub OnPaint(pevent As PaintEventArgs)
        Dim g = pevent.Graphics
        SideMenu.PaintBack(g, Me)
        Dim ink = If(_isCurrent OrElse _hover OrElse _isOpen, Theme.SideOnText, Theme.SideText)
        If _isCurrent OrElse _hover Then
            Dim old = g.SmoothingMode
            g.SmoothingMode = SmoothingMode.AntiAlias
            Dim place As New RectangleF(Theme.Px(10), Theme.Px(2), Width - Theme.Px(20), Height - Theme.Px(4))
            Using path = Draw.RoundedPath(place, Theme.Px(Theme.ButtonRadius)),
                  brush As New SolidBrush(If(_isCurrent, Theme.SideOn, Color.FromArgb(110, Theme.SideOn)))
                g.FillPath(brush, path)
            End Using
            If _isCurrent Then
                Dim high = place.Height * 0.5F
                Using path = Draw.RoundedPath(New RectangleF(place.X, (Height - high) / 2, Theme.Px(3), high), Theme.Px(2)), brush As New SolidBrush(Theme.Mark)
                    g.FillPath(brush, path)
                End Using
            End If
            g.SmoothingMode = old
        End If

        Dim iconWidth = Theme.Px(20)
        Dim iconLeft = If(_isNarrow, (Width - iconWidth) \ 2, Theme.Px(22))
        If _isNarrow OrElse Group Is Nothing Then TextRenderer.DrawText(g, _icon, If(Group Is Nothing, Theme.MenuIconFont, Theme.IconFont), New Rectangle(iconLeft, 0, iconWidth, Height), ink, Draw.OneLine Or TextFormatFlags.HorizontalCenter)
        If _isNarrow Then DrawSmallCount(g) Else DrawWords(g, ink)

        If Focused AndAlso ShowFocusCues Then
            Using pen As New Pen(Theme.Mark, Theme.Px(2))
                g.DrawRectangle(pen, Theme.Px(3), Theme.Px(3), Width - Theme.Px(6), Height - Theme.Px(6))
            End Using
        End If
    End Sub

    Private Sub DrawSmallCount(g As Graphics)
        If _count = 0 OrElse _isOpen Then Return
        Dim words = If(_count > 9, "9+", _count.ToString(Globalization.CultureInfo.InvariantCulture))
        Draw.Pill(g, New Rectangle(Width \ 2 + Theme.Px(6), Theme.Px(3), Theme.Px(21), Theme.Px(16)), words, New StatusColorPair(Theme.Mark, Theme.Side))
    End Sub

    Private Sub DrawWords(g As Graphics, ink As Color)
        Dim right = Width - Theme.Px(18)
        If _hasLines Then
            Dim arrow As New Rectangle(right - Theme.Px(10), 0, Theme.Px(10), Height)
            TextRenderer.DrawText(g, If(_isOpen, Icons.ChevronDown, Icons.ChevronRight), Theme.WindowIconFont, arrow, Theme.SideText, Draw.OneLine Or TextFormatFlags.HorizontalCenter)
            right = arrow.Left - Theme.Px(8)
        End If
        If _count > 0 AndAlso Not _isOpen Then
            Dim words = If(_count > 99, "99+", _count.ToString(Globalization.CultureInfo.InvariantCulture))
            Dim pillWidth = Math.Max(Theme.Px(24), Draw.Measure(words, Theme.SmallStrongFont).Width + Theme.Px(14))
            Dim pill As New Rectangle(right - pillWidth, (Height - Theme.Px(20)) \ 2, pillWidth, Theme.Px(20))
            Draw.Pill(g, pill, words, New StatusColorPair(If(_isCurrent, Theme.Side, Theme.SideOn), Theme.SideOnText))
            right = pill.Left - Theme.Px(8)
        End If
        Dim textLeft = Theme.Px(52)
        TextRenderer.DrawText(g, Text, If(_isCurrent OrElse _isOpen, Theme.BodyStrongFont, Theme.BodyFont), New Rectangle(textLeft, 0, right - textLeft, Height), ink, Draw.OneLine)
    End Sub
End Class

''' <summary>The deep blueberry column at the left: shop name, menu, and sign out at the bottom.</summary>
Public Class SideMenu
    Inherits Panel

    Private ReadOnly _items As New List(Of SideMenuItem)
    Private ReadOnly _name As New ShopLabel With {.Dock = DockStyle.Top, .Height = Theme.BarHeight}
    Private ReadOnly _list As New MenuList With {.Dock = DockStyle.Fill, .Padding = New Padding(0, 8, 0, 0)}
    Private ReadOnly _tip As New ToolTip()

    Public Sub New(shopName As String)
        SetStyle(ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
        BackColor = Theme.Side
        Width = Theme.SideWidth
        Padding = New Padding(0, 0, 0, 16)
        _name.Text = shopName
        Controls.Add(_list)
        Controls.Add(_name)
    End Sub

    ''' <summary>Paints the part of the menu that is behind one of its parts: Side at the top, darker at the bottom.</summary>
    Friend Shared Sub PaintBack(g As Graphics, part As Control)
        Dim top = 0
        Dim menu = part
        While TypeOf menu IsNot SideMenu AndAlso menu.Parent IsNot Nothing
            top += menu.Top
            menu = menu.Parent
        End While
        Using brush As New LinearGradientBrush(New Rectangle(0, -top - 1, Math.Max(1, menu.Width), Math.Max(1, menu.Height) + 2), Theme.Side, Theme.SideDeep, LinearGradientMode.Vertical)
            g.FillRectangle(brush, part.ClientRectangle)
        End Using
    End Sub

    Protected Overrides Sub OnPaintBackground(e As PaintEventArgs)
        PaintBack(e.Graphics, Me)
    End Sub

    Protected Overrides Sub OnSizeChanged(e As EventArgs)
        MyBase.OnSizeChanged(e)
        Invalidate(True)
    End Sub

    Private NotInheritable Class MenuList
        Inherits Panel

        Friend Sub New()
            SetStyle(ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
        End Sub

        Protected Overrides Sub OnPaintBackground(e As PaintEventArgs)
            PaintBack(e.Graphics, Me)
        End Sub
    End Class

    ''' <summary>With a group, the line shows only while a page of that group is open.</summary>
    Public Function AddItem(icon As String, text As String, onClick As Action, Optional group As SideMenuItem = Nothing) As SideMenuItem
        Dim item As New SideMenuItem(icon, text, group) With {.Dock = DockStyle.Top, .TabIndex = _items.Count, .Visible = group Is Nothing}
        AddHandler item.Click, Sub() onClick()
        _items.Add(item)
        _list.Controls.Add(item)
        item.BringToFront()
        Return item
    End Function

    Public Function AddBottomItem(icon As String, text As String, onClick As Action) As SideMenuItem
        Dim item As New SideMenuItem(icon, text) With {.Dock = DockStyle.Bottom, .TabIndex = 100}
        AddHandler item.Click, Sub() onClick()
        Controls.Add(item)
        item.SendToBack()
        Return item
    End Function

    ''' <summary>Icons only, to leave more room for the pages. The words show when the mouse is on an icon.</summary>
    Public Sub SetNarrow(isNarrow As Boolean)
        Width = Theme.Px(If(isNarrow, Theme.SideNarrowWidth, Theme.SideWidth))
        _name.IsNarrow = isNarrow
        For Each item In _list.Controls.OfType(Of SideMenuItem)().Concat(Controls.OfType(Of SideMenuItem)())
            item.IsNarrow = isNarrow
            _tip.SetToolTip(item, If(isNarrow, item.Text, ""))
        Next
    End Sub

    ''' <summary>An administrator can change it in Settings.</summary>
    Public Sub SetShopName(shopName As String)
        _name.Text = shopName
    End Sub

    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing Then _tip.Dispose()
        MyBase.Dispose(disposing)
    End Sub

    Public Sub SetCurrent(current As SideMenuItem)
        Dim open = If(current.Group, current)
        _list.SuspendLayout()
        For i = 0 To _items.Count - 1
            Dim item = _items(i)
            item.IsCurrent = item Is current
            item.IsOpen = item Is open AndAlso _items.Any(Function(child) child.Group Is open)
            If item.Group IsNot Nothing Then item.Visible = item.Group Is open
            ' Docked lines are placed from the last to the first. Hiding one can change that order, so it is set again.
            _list.Controls.SetChildIndex(item, _items.Count - 1 - i)
        Next
        _list.ResumeLayout(True)
    End Sub
End Class

''' <summary>The logo of the shop on a white tile, and its name beside it. In a narrow menu only the logo.</summary>
Public Class ShopLabel
    Inherits CaptionLabel

    Private _isNarrow As Boolean

    Public Sub New()
        SetStyle(ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
        AutoSize = False
        UseMnemonic = False
    End Sub

    Public WriteOnly Property IsNarrow As Boolean
        Set(value As Boolean)
            _isNarrow = value
            Invalidate()
        End Set
    End Property

    Protected Overrides Sub OnTextChanged(e As EventArgs)
        MyBase.OnTextChanged(e)
        Invalidate()
    End Sub

    Protected Overrides Sub OnPaintBackground(e As PaintEventArgs)
        SideMenu.PaintBack(e.Graphics, Me)
    End Sub

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        Dim side = Theme.Px(36)
        Dim tile As New Rectangle(If(_isNarrow, (Width - side) \ 2, Theme.Px(14)), (Height - side) \ 2, side, side)
        Photos.Paint(e.Graphics, tile, "logo-cake.png", Text)
        If _isNarrow Then Return
        Dim left = tile.Right + Theme.Px(10)
        Dim room As New Rectangle(left, 0, Width - left - Theme.Px(8), Height)
        ' A long name gets smaller letters before it is cut off
        Dim font = If(Draw.Measure(Text, Theme.BrandFont).Width <= room.Width, Theme.BrandFont, Theme.BodyStrongFont)
        TextRenderer.DrawText(e.Graphics, Text, font, room, Theme.SideOnText, Draw.OneLine)
    End Sub
End Class

''' <summary>Text in the top bar. The mouse goes through it to the window, so the window can be dragged there.</summary>
Public Class CaptionLabel
    Inherits Label

    Protected Overrides Sub WndProc(ByRef m As Message)
        MyBase.WndProc(m)
        If m.Msg = &H84 Then m.Result = New IntPtr(-1)
    End Sub
End Class

''' <summary>The empty part of the top bar. The window can be dragged there.</summary>
Public Class CaptionPanel
    Inherits Panel

    Protected Overrides Sub WndProc(ByRef m As Message)
        MyBase.WndProc(m)
        If m.Msg = &H84 Then m.Result = New IntPtr(-1)
    End Sub
End Class
