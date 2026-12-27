Imports System.ComponentModel
Imports System.Drawing
Imports System.Windows.Forms

''' <summary>Minimize, maximize and close, drawn by the app. Works on the window that holds it.</summary>
Public Class WindowButtons
    Inherits Control

    Private ReadOnly _items As WindowButton() = {New WindowButton(), New WindowButton(), New WindowButton()}
    Private _window As Form
    Private _onDark As Boolean

    Public Sub New()
        BackColor = Theme.Bar
        Size = New Size(WindowButton.ButtonWidth * 3, Theme.BarHeight)
        For i = 0 To 2
            _items(i).SetBounds(i * WindowButton.ButtonWidth, 0, WindowButton.ButtonWidth, Theme.BarHeight)
            _items(i).Anchor = AnchorStyles.Top Or AnchorStyles.Bottom Or AnchorStyles.Left
            Controls.Add(_items(i))
        Next
        _items(0).SetLook(Icons.Minimize, "Minimize", False)
        _items(2).SetLook(Icons.CloseWindow, "Close", True)
        AddHandler _items(0).Click, Sub() _window.WindowState = FormWindowState.Minimized
        AddHandler _items(1).Click, Sub() _window.WindowState = If(_window.WindowState = FormWindowState.Maximized, FormWindowState.Normal, FormWindowState.Maximized)
        AddHandler _items(2).Click, Sub() _window.Close()
        ShowState()
    End Sub

    ''' <summary>For a place with the deep blueberry colour behind it.</summary>
    <DefaultValue(False)>
    Public Property OnDark As Boolean
        Get
            Return _onDark
        End Get
        Set(value As Boolean)
            _onDark = value
            BackColor = If(value, Theme.Side, Theme.Bar)
            Invalidate(True)
        End Set
    End Property

    Protected Overrides Sub OnParentChanged(e As EventArgs)
        MyBase.OnParentChanged(e)
        Watch()
    End Sub

    Protected Overrides Sub OnHandleCreated(e As EventArgs)
        MyBase.OnHandleCreated(e)
        Watch()
    End Sub

    Private Sub Watch()
        Dim found = FindForm()
        If found Is _window Then Return
        If _window IsNot Nothing Then RemoveHandler _window.SizeChanged, AddressOf OnWindowSizeChanged
        _window = found
        If _window IsNot Nothing Then AddHandler _window.SizeChanged, AddressOf OnWindowSizeChanged
        ShowState()
    End Sub

    Private Sub OnWindowSizeChanged(sender As Object, e As EventArgs)
        ShowState()
    End Sub

    Private Sub ShowState()
        If _window Is Nothing OrElse _window.WindowState = FormWindowState.Maximized Then
            _items(1).SetLook(Icons.Restore, "Restore down", False)
        Else
            _items(1).SetLook(Icons.Maximize, "Maximize", False)
        End If
    End Sub

    ''' <summary>One of the three. The mouse only: Alt+F4 and Windows key + arrows do the same by keyboard.</summary>
    Private NotInheritable Class WindowButton
        Inherits Control

        Friend Const ButtonWidth As Integer = 46
        Private _glyph As String = ""
        Private _isClose As Boolean
        Private _hover As Boolean
        Private _pressed As Boolean

        Friend Sub New()
            SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
            SetStyle(ControlStyles.Selectable Or ControlStyles.StandardDoubleClick, False)
            AccessibleRole = AccessibleRole.PushButton
        End Sub

        Friend Sub SetLook(glyph As String, name As String, isClose As Boolean)
            _glyph = glyph
            _isClose = isClose
            AccessibleName = name
            Invalidate()
        End Sub

        Protected Overrides Sub OnMouseEnter(e As EventArgs)
            _hover = True
            Invalidate()
            MyBase.OnMouseEnter(e)
        End Sub

        Protected Overrides Sub OnMouseLeave(e As EventArgs)
            _hover = False
            Invalidate()
            MyBase.OnMouseLeave(e)
        End Sub

        Protected Overrides Sub OnMouseDown(e As MouseEventArgs)
            _pressed = e.Button = MouseButtons.Left
            Invalidate()
            MyBase.OnMouseDown(e)
        End Sub

        Protected Overrides Sub OnMouseUp(e As MouseEventArgs)
            _pressed = False
            Invalidate()
            MyBase.OnMouseUp(e)
        End Sub

        Protected Overrides Sub OnVisibleChanged(e As EventArgs)
            _hover = False
            MyBase.OnVisibleChanged(e)
        End Sub

        Protected Overrides Sub OnPaint(e As PaintEventArgs)
            Dim onDark = DirectCast(Parent, WindowButtons).OnDark
            Dim back = Parent.BackColor
            Dim ink = If(onDark, Theme.SideText, Theme.BarMuted)
            If _hover AndAlso _isClose Then
                back = If(_pressed, Theme.CancelledText, Theme.BadText)
                ink = Theme.OnAccent
            ElseIf _hover Then
                back = If(onDark, Theme.SideOn, If(_pressed, Theme.Selected, Theme.Head))
                ink = If(onDark, Theme.SideOnText, Theme.BarText)
            End If
            e.Graphics.Clear(back)
            TextRenderer.DrawText(e.Graphics, _glyph, Theme.WindowIconFont, ClientRectangle, ink, Draw.OneLine Or TextFormatFlags.HorizontalCenter)
        End Sub
    End Class
End Class
