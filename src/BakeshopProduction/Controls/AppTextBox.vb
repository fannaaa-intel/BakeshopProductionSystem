Imports System.ComponentModel
Imports System.Drawing
Imports System.Runtime.InteropServices
Imports System.Windows.Forms

''' <summary>One line of text in a rounded box, with an optional icon and a grey hint. Give it an AccessibleName.</summary>
Public Class AppTextBox
    Inherits Control

    Private ReadOnly _box As New TextBox With {.BorderStyle = BorderStyle.None, .Font = Theme.BodyFont, .ForeColor = Theme.Text, .BackColor = Theme.Surface}
    Private _icon As String = ""
    Private _hint As String = ""

    Public Sub New()
        SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
        SetStyle(ControlStyles.Selectable, False)
        Size = New Size(240, Theme.ControlHeight)
        Cursor = Cursors.IBeam
        Controls.Add(_box)
        AddHandler _box.TextChanged, Sub() OnTextChanged(EventArgs.Empty)
        AddHandler _box.KeyDown, Sub(s, e) OnKeyDown(e)
        AddHandler _box.GotFocus, Sub() Invalidate()
        AddHandler _box.LostFocus, Sub() Invalidate()
        AddHandler _box.HandleCreated, Sub() ShowHint()
    End Sub

    <DefaultValue("")>
    Public Property Icon As String
        Get
            Return _icon
        End Get
        Set(value As String)
            _icon = value
            PerformLayout()
            Invalidate()
        End Set
    End Property

    ''' <summary>Grey words while the box is empty.</summary>
    <DefaultValue("")>
    Public Property Hint As String
        Get
            Return _hint
        End Get
        Set(value As String)
            _hint = value
            ShowHint()
        End Set
    End Property

    ''' <summary>Shows dots instead of the letters.</summary>
    <DefaultValue(False)>
    Public Property IsPassword As Boolean
        Get
            Return _box.UseSystemPasswordChar
        End Get
        Set(value As Boolean)
            _box.UseSystemPasswordChar = value
        End Set
    End Property

    Public Property MaxLength As Integer
        Get
            Return _box.MaxLength
        End Get
        Set(value As Integer)
            _box.MaxLength = value
        End Set
    End Property

    Public Overrides Property Text As String
        Get
            Return _box.Text
        End Get
        Set(value As String)
            _box.Text = value
        End Set
    End Property

    Public Sub FocusText()
        _box.Focus()
        _box.SelectAll()
    End Sub

    Protected Overrides Sub OnParentChanged(e As EventArgs)
        MyBase.OnParentChanged(e)
        _box.AccessibleName = AccessibleName
    End Sub

    Protected Overrides Sub OnClick(e As EventArgs)
        MyBase.OnClick(e)
        _box.Focus()
    End Sub

    Protected Overrides Sub OnLayout(levent As LayoutEventArgs)
        MyBase.OnLayout(levent)
        Dim left = Theme.Px(If(_icon = "", 12, 36))
        _box.SetBounds(left, (Height - _box.Height) \ 2, Math.Max(10, Width - left - Theme.Px(12)), _box.Height)
    End Sub

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        e.Graphics.Clear(If(Parent Is Nothing, Theme.Surface, Parent.BackColor))
        Draw.InputBox(e.Graphics, ClientRectangle, _box.Focused)
        If _icon <> "" Then
            TextRenderer.DrawText(e.Graphics, _icon, Theme.IconFont, New Rectangle(Theme.Px(12), 0, Theme.Px(18), Height),
                If(_box.Focused, Theme.Accent, Theme.Muted), Draw.OneLine)
        End If
    End Sub

    Private Sub ShowHint()
        If _box.IsHandleCreated Then NativeMethods.SendMessage(_box.Handle, &H1501, New IntPtr(1), _hint)
    End Sub

    Private NotInheritable Class NativeMethods
        Private Sub New()
        End Sub

        <DllImport("user32.dll", CharSet:=CharSet.Unicode)>
        Friend Shared Function SendMessage(window As IntPtr, message As Integer, wParam As IntPtr, lParam As String) As IntPtr
        End Function
    End Class
End Class
