Imports System.Collections.Generic
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Linq
Imports System.Runtime.InteropServices
Imports System.Windows.Forms

''' <summary>A drop-down list in the same rounded box as AppTextBox. Give it an AccessibleName.</summary>
Public Class AppComboBox
    Inherits Control

    Private ReadOnly _holder As New Panel With {.BackColor = Theme.Surface}
    Private ReadOnly _box As New SlimComboBox With {.DropDownStyle = ComboBoxStyle.DropDownList, .FlatStyle = FlatStyle.Flat, .Font = Theme.BodyFont,
        .ForeColor = Theme.Text, .BackColor = Theme.Surface}

    Public Event ChosenChanged As EventHandler

    Public Sub New()
        SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
        SetStyle(ControlStyles.Selectable, False)
        Size = New Size(240, Theme.ControlHeight)
        Cursor = Cursors.Hand
        _holder.Controls.Add(_box)
        Controls.Add(_holder)
        AddHandler _box.SelectedIndexChanged, Sub() RaiseEvent ChosenChanged(Me, EventArgs.Empty)
        AddHandler _box.GotFocus, Sub() Invalidate()
        AddHandler _box.LostFocus, Sub() Invalidate()
    End Sub

    ''' <summary>The words come from ToString of each choice.</summary>
    Public Sub SetChoices(Of T)(choices As IEnumerable(Of T), chosen As T)
        _box.Items.Clear()
        _box.Items.AddRange(choices.Cast(Of Object)().ToArray())
        _box.SelectedItem = chosen
        _box.FitList()
    End Sub

    Public ReadOnly Property Chosen As Object
        Get
            Return _box.SelectedItem
        End Get
    End Property

    ''' <summary>True while the list is open. Enter and Esc belong to the list then.</summary>
    Public ReadOnly Property IsOpen As Boolean
        Get
            Return _box.DroppedDown
        End Get
    End Property

    Protected Overrides Sub OnParentChanged(e As EventArgs)
        MyBase.OnParentChanged(e)
        _box.AccessibleName = AccessibleName
    End Sub

    Protected Overrides Sub OnClick(e As EventArgs)
        MyBase.OnClick(e)
        _box.Focus()
        _box.DroppedDown = True
    End Sub

    ' The holder cuts off the square border and the grey arrow of the box. The arrow is drawn here instead.
    Protected Overrides Sub OnLayout(levent As LayoutEventArgs)
        MyBase.OnLayout(levent)
        Dim edge = Theme.Px(2)
        Dim inner = _box.Height - edge * 2
        _holder.SetBounds(Theme.Px(8), (Height - inner) \ 2, Math.Max(10, Width - Theme.Px(38)), inner)
        _box.SetBounds(-edge, -edge, _holder.Width + edge + SystemInformation.VerticalScrollBarWidth + edge, _box.Height)
    End Sub

    ' Windows draws its own grey edge around a box that is off, so only its words are drawn then
    Protected Overrides Sub OnEnabledChanged(e As EventArgs)
        _holder.Visible = Enabled
        MyBase.OnEnabledChanged(e)
        Invalidate()
    End Sub

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        e.Graphics.Clear(If(Parent Is Nothing, Theme.Surface, Parent.BackColor))
        Draw.InputBox(e.Graphics, ClientRectangle, _box.Focused)
        If Not Enabled Then TextRenderer.DrawText(e.Graphics, _box.Text, Theme.BodyFont, New Rectangle(Theme.Px(10), 0, Math.Max(10, Width - Theme.Px(44)), Height), Theme.Muted, Draw.OneLine)
        TextRenderer.DrawText(e.Graphics, Icons.ChevronDown, Theme.WindowIconFont, New Rectangle(Width - Theme.Px(30), 0, Theme.Px(18), Height), Theme.Muted, Draw.OneLine Or TextFormatFlags.HorizontalCenter)
    End Sub
End Class

''' <summary>The Windows drop-down with roomy rows and the thin scroll bar in its list.</summary>
Friend Class SlimComboBox
    Inherits ComboBox

    Private Const RowsShown As Integer = 8
    Private Const SetRowHeight As Integer = &H153
    Private ReadOnly _scroll As New SlimListScroll()

    Public Sub New()
        DrawMode = DrawMode.OwnerDrawFixed
        IntegralHeight = False
    End Sub

    Private Shared ReadOnly Property RowHeight As Integer
        Get
            Return Theme.Px(34)
        End Get
    End Property

    Protected Overrides ReadOnly Property CreateParams As CreateParams
        Get
            Dim settings = MyBase.CreateParams
            settings.Style = settings.Style And Not SlimListScroll.WindowsScrollBar
            Return settings
        End Get
    End Property

    ''' <summary>As high as its rows, and never more than eight.</summary>
    Public Sub FitList()
        DropDownHeight = Math.Max(1, Math.Min(RowsShown, Items.Count)) * RowHeight + 2
    End Sub

    Protected Overrides Sub OnHandleCreated(e As EventArgs)
        MyBase.OnHandleCreated(e)
        NativeMethods.SendMessage(Handle, SetRowHeight, IntPtr.Zero, New IntPtr(RowHeight))
        Dim parts As New NativeMethods.ComboParts With {.Size = Marshal.SizeOf(GetType(NativeMethods.ComboParts))}
        If NativeMethods.GetComboBoxInfo(Handle, parts) AndAlso parts.List <> IntPtr.Zero Then _scroll.AssignHandle(parts.List)
    End Sub

    Protected Overrides Sub OnHandleDestroyed(e As EventArgs)
        _scroll.ReleaseHandle()
        MyBase.OnHandleDestroyed(e)
    End Sub

    Protected Overrides Sub OnDrawItem(e As DrawItemEventArgs)
        If e.Index < 0 OrElse e.Index >= Items.Count Then Return
        Dim isInBox = e.State.HasFlag(DrawItemState.ComboBoxEdit)
        Dim words = GetItemText(Items(e.Index))
        Using buffer = BufferedGraphicsManager.Current.Allocate(e.Graphics, e.Bounds)
            Dim g = buffer.Graphics
            Using back As New SolidBrush(Theme.Surface)
                g.FillRectangle(back, e.Bounds)
            End Using
            If Not isInBox AndAlso e.State.HasFlag(DrawItemState.Selected) Then
                g.SmoothingMode = SmoothingMode.AntiAlias
                Using path = Draw.RoundedPath(New RectangleF(e.Bounds.X + Theme.Px(4), e.Bounds.Y + Theme.Px(2), e.Bounds.Width - Theme.Px(18), e.Bounds.Height - Theme.Px(4)), Theme.Px(6)), brush As New SolidBrush(Theme.Selected)
                    g.FillPath(brush, path)
                End Using
            End If
            Dim left = If(isInBox, 0, Theme.Px(12))
            TextRenderer.DrawText(g, words, Font, New Rectangle(e.Bounds.X + left, e.Bounds.Y, e.Bounds.Width - left - If(isInBox, 0, Theme.Px(16)), e.Bounds.Height),
                If(Enabled, Theme.Text, Theme.Muted), Draw.OneLine Or TextFormatFlags.PreserveGraphicsTranslateTransform)
            buffer.Render()
        End Using
    End Sub

    Private NotInheritable Class NativeMethods
        Private Sub New()
        End Sub

        <StructLayout(LayoutKind.Sequential)>
        Friend Structure Area
            Public Left As Integer
            Public Top As Integer
            Public Right As Integer
            Public Bottom As Integer
        End Structure

        <StructLayout(LayoutKind.Sequential)>
        Friend Structure ComboParts
            Public Size As Integer
            Public Item As Area
            Public Button As Area
            Public ButtonState As Integer
            Public Combo As IntPtr
            Public Edit As IntPtr
            Public List As IntPtr
        End Structure

        <DllImport("user32.dll")>
        Friend Shared Function GetComboBoxInfo(combo As IntPtr, ByRef parts As ComboParts) As Boolean
        End Function

        <DllImport("user32.dll")>
        Friend Shared Function SendMessage(window As IntPtr, message As Integer, wParam As IntPtr, lParam As IntPtr) As IntPtr
        End Function
    End Class
End Class
