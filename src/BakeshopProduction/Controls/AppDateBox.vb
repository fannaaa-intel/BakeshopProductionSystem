Imports System.Drawing
Imports System.Runtime.InteropServices
Imports System.Windows.Forms

''' <summary>A date in the same rounded box as AppTextBox. Give it an AccessibleName.</summary>
Public Class AppDateBox
    Inherits Control

    Private ReadOnly _holder As New Panel With {.BackColor = Theme.Surface}
    Private ReadOnly _picker As New DateTimePicker With {.Format = DateTimePickerFormat.Custom, .CustomFormat = Display.DateFormat, .Font = Theme.BodyFont}

    Private _anyText As String = ""

    Public Event DayChanged As EventHandler

    Public Sub New()
        SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
        SetStyle(ControlStyles.Selectable, False)
        Size = New Size(160, Theme.ControlHeight)
        Cursor = Cursors.Hand
        _holder.Controls.Add(_picker)
        Controls.Add(_holder)
        AddHandler _picker.GotFocus, Sub() Invalidate()
        AddHandler _picker.LostFocus, Sub() Invalidate()
        AddHandler _picker.ValueChanged,
            Sub()
                ShowAny()
                RaiseEvent DayChanged(Me, EventArgs.Empty)
            End Sub
    End Sub

    Public Property Value As Date
        Get
            Return _picker.Value.Date
        End Get
        Set(value As Date)
            _picker.Value = value
        End Set
    End Property

    ''' <summary>The date may stay open: a tick box in front, and these words while it is off.</summary>
    Public Sub MakeOptional(anyText As String)
        _anyText = anyText
        _picker.ShowCheckBox = True
        _picker.Checked = False
        ShowAny()
    End Sub

    ''' <summary>The chosen day, or Nothing if the tick box is off.</summary>
    Public Property Day As Date?
        Get
            Return If(_picker.ShowCheckBox AndAlso Not _picker.Checked, New Date?(), Value)
        End Get
        Set(value As Date?)
            If value.HasValue Then _picker.Value = value.Value
            _picker.Checked = value.HasValue
            ShowAny()
        End Set
    End Property

    Private Sub ShowAny()
        If _anyText = "" Then Return
        Dim format = If(_picker.Checked, Display.DateFormat, $"'{_anyText}'")
        If _picker.CustomFormat <> format Then _picker.CustomFormat = format
    End Sub

    ''' <summary>No earlier day can be chosen.</summary>
    Public Sub SetFirstDay(day As Date)
        If _picker.Value.Date < day Then _picker.Value = day
        _picker.MinDate = day
    End Sub

    Protected Overrides Sub OnParentChanged(e As EventArgs)
        MyBase.OnParentChanged(e)
        _picker.AccessibleName = AccessibleName
    End Sub

    ' A click beside the date, for example on the calendar sign, opens the calendar like Alt+Down does
    Protected Overrides Sub OnClick(e As EventArgs)
        MyBase.OnClick(e)
        _picker.Focus()
        NativeMethods.SendMessage(_picker.Handle, &H104, New IntPtr(Keys.Down), New IntPtr(&H20000001))
    End Sub

    ' The holder cuts off the square Windows border and button of the picker. The calendar sign is drawn here instead.
    Protected Overrides Sub OnLayout(levent As LayoutEventArgs)
        MyBase.OnLayout(levent)
        Dim edge = Theme.Px(2)
        Dim inner = _picker.Height - edge * 2
        _holder.SetBounds(Theme.Px(8), (Height - inner) \ 2, Math.Max(10, Width - Theme.Px(44)), inner)
        _picker.SetBounds(-edge, -edge, _holder.Width + edge * 2 + Theme.Px(36), _picker.Height)
    End Sub

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        e.Graphics.Clear(If(Parent Is Nothing, Theme.Surface, Parent.BackColor))
        Draw.InputBox(e.Graphics, ClientRectangle, _picker.Focused)
        TextRenderer.DrawText(e.Graphics, Icons.Calendar, Theme.IconFont, New Rectangle(Width - Theme.Px(32), 0, Theme.Px(20), Height), If(_picker.Focused, Theme.Accent, Theme.Muted), Draw.OneLine)
    End Sub

    Private NotInheritable Class NativeMethods
        Private Sub New()
        End Sub

        <DllImport("user32.dll")>
        Friend Shared Function SendMessage(window As IntPtr, message As Integer, wParam As IntPtr, lParam As IntPtr) As IntPtr
        End Function
    End Class
End Class
