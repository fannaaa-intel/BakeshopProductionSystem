Imports System.Drawing
Imports System.Windows.Forms

''' <summary>A date in the same rounded box as AppTextBox. Give it an AccessibleName.</summary>
Public Class AppDateBox
    Inherits Control

    Private ReadOnly _holder As New Panel With {.BackColor = Theme.Surface}
    Private ReadOnly _picker As New DateTimePicker With {.Format = DateTimePickerFormat.Custom, .CustomFormat = Display.DateFormat, .Font = Theme.BodyFont}

    Public Sub New()
        SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
        SetStyle(ControlStyles.Selectable, False)
        Size = New Size(160, Theme.ControlHeight)
        _holder.Controls.Add(_picker)
        Controls.Add(_holder)
        AddHandler _picker.GotFocus, Sub() Invalidate()
        AddHandler _picker.LostFocus, Sub() Invalidate()
    End Sub

    Public Property Value As Date
        Get
            Return _picker.Value.Date
        End Get
        Set(value As Date)
            _picker.Value = value
        End Set
    End Property

    ''' <summary>No earlier day can be chosen.</summary>
    Public Sub SetFirstDay(day As Date)
        If _picker.Value.Date < day Then _picker.Value = day
        _picker.MinDate = day
    End Sub

    Protected Overrides Sub OnParentChanged(e As EventArgs)
        MyBase.OnParentChanged(e)
        _picker.AccessibleName = AccessibleName
    End Sub

    ' The holder cuts off the square Windows border of the picker
    Protected Overrides Sub OnLayout(levent As LayoutEventArgs)
        MyBase.OnLayout(levent)
        Dim edge = Theme.Px(2)
        Dim inner = _picker.Height - edge * 2
        _holder.SetBounds(Theme.Px(8), (Height - inner) \ 2, Math.Max(10, Width - Theme.Px(12)), inner)
        _picker.SetBounds(-edge, -edge, _holder.Width + edge * 2, _picker.Height)
    End Sub

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        e.Graphics.Clear(If(Parent Is Nothing, Theme.Surface, Parent.BackColor))
        Draw.Box(e.Graphics, ClientRectangle, Theme.Px(Theme.ButtonRadius), Theme.Surface, If(_picker.Focused, Theme.Accent, Theme.InputLine))
    End Sub
End Class
