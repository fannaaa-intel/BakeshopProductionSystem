Imports System.Drawing
Imports System.Windows.Forms

''' <summary>Shows a StackPanel that may be higher than the room there is. Then it scrolls, with the same thin bar as the tables.
''' The bar lies in the empty edge of the card, so the parts keep their width.</summary>
Public Class ScrollHolder
    Inherits Panel

    Private ReadOnly _stack As StackPanel
    Private ReadOnly _bar As New ThinBar With {.Visible = False}
    ' How far the user scrolled. It stays when the parts are filled again and are lower for a moment.
    Private _wanted As Integer

    Public Sub New(stack As StackPanel)
        _stack = stack
        Dock = DockStyle.Fill
        DoubleBuffered = True
        stack.AutoSize = True
        stack.AutoSizeMode = AutoSizeMode.GrowAndShrink
        stack.Dock = DockStyle.Top
        Controls.Add(stack)
        AddHandler stack.SizeChanged, Sub() PerformLayout()
        AddHandler stack.VisibleChanged, Sub() ShowBar()
        AddHandler _bar.Dragged, Sub(place) ScrollTo(place)
    End Sub

    ''' <summary>For another row: start at the top again.</summary>
    Public Sub GoToTop()
        ScrollTo(0)
    End Sub

    Private Sub ScrollTo(place As Integer)
        _wanted = Math.Max(0, Math.Min(_stack.Height - ClientSize.Height, place))
        PerformLayout()
    End Sub

    Private ReadOnly Property Place As Integer
        Get
            Return If(_stack Is Nothing, 0, Math.Max(0, Math.Min(_stack.Height - ClientSize.Height, _wanted)))
        End Get
    End Property

    ''' <summary>Where the parts are laid out. Scrolled down, it starts above the panel.</summary>
    Public Overrides ReadOnly Property DisplayRectangle As Rectangle
        Get
            Return New Rectangle(0, -Place, ClientSize.Width, ClientSize.Height)
        End Get
    End Property

    Private Sub ShowBar()
        If Parent Is Nothing Then Return
        Dim isNeeded = _stack.Visible AndAlso _stack.Height > ClientSize.Height AndAlso ClientSize.Height > 0
        If isNeeded Then
            _bar.SetBounds(Right + Theme.Px(3), Top, Math.Max(1, Parent.ClientSize.Width - Right - Theme.Px(4)), Height)
            _bar.SetPlace(Place, ClientSize.Height, _stack.Height)
        End If
        _bar.Visible = isNeeded
    End Sub

    Protected Overrides Sub OnLayout(e As LayoutEventArgs)
        MyBase.OnLayout(e)
        If _stack IsNot Nothing Then ShowBar()
    End Sub

    Protected Overrides Sub OnLocationChanged(e As EventArgs)
        MyBase.OnLocationChanged(e)
        If _stack IsNot Nothing Then ShowBar()
    End Sub

    Protected Overrides Sub OnParentChanged(e As EventArgs)
        MyBase.OnParentChanged(e)
        If Parent IsNot Nothing Then Parent.Controls.Add(_bar)
    End Sub

    ' Windows sends the wheel to the part under the mouse, and that one passes it on to here
    Protected Overrides Sub OnMouseWheel(e As MouseEventArgs)
        MyBase.OnMouseWheel(e)
        If _stack.Height > ClientSize.Height Then ScrollTo(Place - CInt(e.Delta / 120.0 * Theme.Px(60)))
    End Sub

    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing Then _bar.Dispose()
        MyBase.Dispose(disposing)
    End Sub

    Private Class ThinBar
        Inherits Control

        Private _place As Integer
        Private _room As Integer
        Private _full As Integer
        ' Where the mouse holds the thumb, or -1
        Private _grip As Integer = -1
        Private _isHot As Boolean

        Friend Event Dragged(place As Integer)

        Friend Sub New()
            SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
            SetStyle(ControlStyles.Selectable, False)
            AccessibleRole = AccessibleRole.ScrollBar
            AccessibleName = "Scroll the details"
        End Sub

        Friend Sub SetPlace(place As Integer, room As Integer, full As Integer)
            _place = place
            _room = room
            _full = full
            Invalidate()
        End Sub

        Private Function Thumb() As Rectangle
            Return Draw.ScrollThumbBounds(ClientRectangle, _place, _room, _full)
        End Function

        Protected Overrides Sub OnMouseDown(e As MouseEventArgs)
            MyBase.OnMouseDown(e)
            Dim bounds = Thumb()
            If e.Button <> MouseButtons.Left OrElse bounds.IsEmpty Then Return
            _grip = If(e.Y >= bounds.Top AndAlso e.Y <= bounds.Bottom, e.Y - bounds.Top, bounds.Height \ 2)
            DragTo(e.Y)
        End Sub

        Protected Overrides Sub OnMouseMove(e As MouseEventArgs)
            MyBase.OnMouseMove(e)
            If _grip >= 0 Then DragTo(e.Y)
        End Sub

        Private Sub DragTo(mouseY As Integer)
            RaiseEvent Dragged(Draw.RowAtThumb(mouseY - _grip, ClientRectangle, Thumb().Height, _room, _full))
            Invalidate()
        End Sub

        Protected Overrides Sub OnMouseCaptureChanged(e As EventArgs)
            MyBase.OnMouseCaptureChanged(e)
            If Capture Then Return
            _grip = -1
            Invalidate()
        End Sub

        Protected Overrides Sub OnMouseEnter(e As EventArgs)
            MyBase.OnMouseEnter(e)
            _isHot = True
            Invalidate()
        End Sub

        Protected Overrides Sub OnMouseLeave(e As EventArgs)
            MyBase.OnMouseLeave(e)
            _isHot = False
            Invalidate()
        End Sub

        Protected Overrides Sub OnPaint(e As PaintEventArgs)
            e.Graphics.Clear(If(Parent Is Nothing, Theme.Surface, Parent.BackColor))
            Dim bounds = Thumb()
            If Not bounds.IsEmpty Then Draw.ScrollThumb(e.Graphics, bounds, _isHot, _grip >= 0)
        End Sub
    End Class
End Class
