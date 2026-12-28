Imports System.Drawing
Imports System.Runtime.InteropServices
Imports System.Windows.Forms

''' <summary>The thin scroll bar for a list that Windows draws: a ListBox, or the open list of a drop-down.
''' The list itself must be made without WS_VSCROLL, so the big Windows scroll bar never shows.</summary>
Friend Class SlimListScroll
    Inherits NativeWindow

    ''' <summary>Take this away from the window style of the list.</summary>
    Friend Const WindowsScrollBar As Integer = &H200000

    Private Const PaintMessage As Integer = &HF
    Private Const MouseMoveMessage As Integer = &H200
    Private Const ButtonDownMessage As Integer = &H201
    Private Const ButtonUpMessage As Integer = &H202
    Private Const DoubleClickMessage As Integer = &H203
    Private Const WheelMessage As Integer = &H20A
    Private Const CaptureLostMessage As Integer = &H215
    Private Const MouseLeaveMessage As Integer = &H2A3
    Private Const GetCount As Integer = &H18B
    Private Const GetTopIndex As Integer = &H18E
    Private Const SetTopIndex As Integer = &H197
    Private Const GetItemHeight As Integer = &H1A1

    Private _top As Integer
    ' Where the mouse holds the thumb, or -1
    Private _grip As Integer = -1
    Private _isHot As Boolean
    Private _ownsMouse As Boolean
    Private _wheel As Integer

    Protected Overrides Sub WndProc(ByRef m As Message)
        Select Case m.Msg
            Case WheelMessage
                ' A touch pad sends many small steps
                _wheel += CInt(m.WParam.ToInt64() >> 16 And &HFFFF)
                If (m.WParam.ToInt64() >> 16 And &H8000) <> 0 Then _wheel -= &H10000
                Dim rows = _wheel \ 40
                _wheel -= rows * 40
                If rows <> 0 Then ScrollTo(Ask(GetTopIndex) - rows)
                m.Result = IntPtr.Zero
                Return
            Case ButtonDownMessage, DoubleClickMessage
                Dim thumb = ThumbBounds()
                Dim place = PlaceOf(m)
                If IsOnBar(place, thumb) Then
                    _grip = If(place.Y >= thumb.Top AndAlso place.Y <= thumb.Bottom, place.Y - thumb.Top, thumb.Height \ 2)
                    ' An open drop-down already holds the mouse, and must keep it
                    _ownsMouse = NativeMethods.GetCapture() <> Handle
                    If _ownsMouse Then NativeMethods.SetCapture(Handle)
                    DragTo(place.Y)
                    Redraw()
                    Return
                End If
            Case MouseMoveMessage
                Dim place = PlaceOf(m)
                If _grip >= 0 Then
                    DragTo(place.Y)
                    Return
                End If
                SetHot(IsOnBar(place, ThumbBounds()))
            Case MouseLeaveMessage
                If _grip < 0 Then SetHot(False)
            Case ButtonUpMessage
                If _grip >= 0 Then
                    _grip = -1
                    If _ownsMouse Then NativeMethods.ReleaseCapture()
                    Redraw()
                    Return
                End If
            Case CaptureLostMessage
                _grip = -1
                ' Letting go of the thumb must not close an open drop-down
                If _ownsMouse Then
                    _ownsMouse = False
                    m.Result = IntPtr.Zero
                    Redraw()
                    Return
                End If
        End Select

        MyBase.WndProc(m)
        If Handle = IntPtr.Zero Then Return
        If m.Msg = PaintMessage Then
            DrawThumb()
        ElseIf Ask(GetTopIndex) <> _top Then
            ' Windows moves the picture of the rows, and the thumb with it
            Redraw()
        End If
    End Sub

    ' Goes straight to the list, not through WndProc again
    Private Function Ask(message As Integer, Optional value As Integer = 0) As Integer
        Dim question = System.Windows.Forms.Message.Create(Handle, message, New IntPtr(value), IntPtr.Zero)
        DefWndProc(question)
        Return CInt(question.Result.ToInt64())
    End Function

    Private Shared Function PlaceOf(m As Message) As Point
        Dim both = m.LParam.ToInt64()
        Return New Point(Signed(both And &HFFFF), Signed(both >> 16 And &HFFFF))
    End Function

    Private Shared Function Signed(value As Long) As Integer
        Return CInt(If(value >= &H8000, value - &H10000, value))
    End Function

    Private Function ListSize() As Size
        Dim area As NativeMethods.Area
        NativeMethods.GetClientRect(Handle, area)
        Return New Size(area.Right, area.Bottom)
    End Function

    Private Function RowsThatFit(height As Integer) As Integer
        Return Math.Max(1, height \ Math.Max(1, Ask(GetItemHeight)))
    End Function

    ' Empty if everything fits
    Private Function ThumbBounds() As Rectangle
        Dim size = ListSize()
        Return Draw.ScrollThumbBounds(New Rectangle(0, 0, size.Width, size.Height), Ask(GetTopIndex), RowsThatFit(size.Height), Ask(GetCount))
    End Function

    Private Shared Function IsOnBar(place As Point, thumb As Rectangle) As Boolean
        Return Not thumb.IsEmpty AndAlso place.X >= thumb.X - Theme.Px(4) AndAlso place.X <= thumb.Right + Theme.Px(4) AndAlso place.Y >= 0
    End Function

    Private Sub SetHot(value As Boolean)
        If value = _isHot Then Return
        _isHot = value
        Redraw()
    End Sub

    Private Sub ScrollTo(row As Integer)
        Dim last = Math.Max(0, Ask(GetCount) - RowsThatFit(ListSize().Height))
        Ask(SetTopIndex, Math.Max(0, Math.Min(last, row)))
        Redraw()
    End Sub

    Private Sub DragTo(mouseY As Integer)
        Dim thumb = ThumbBounds()
        Dim size = ListSize()
        If thumb.IsEmpty Then Return
        ScrollTo(Draw.RowAtThumb(mouseY - _grip, New Rectangle(0, 0, size.Width, size.Height), thumb.Height, RowsThatFit(size.Height), Ask(GetCount)))
    End Sub

    Private Sub Redraw()
        _top = Ask(GetTopIndex)
        NativeMethods.InvalidateRect(Handle, IntPtr.Zero, False)
        ' Below the last row nothing is drawn, so that part is wiped
        Dim size = ListSize()
        Dim rowsEnd = (Ask(GetCount) - _top) * Ask(GetItemHeight)
        If rowsEnd >= size.Height Then Return
        Dim rest As New NativeMethods.Area With {.Left = 0, .Top = rowsEnd, .Right = size.Width, .Bottom = size.Height}
        NativeMethods.InvalidateArea(Handle, rest, True)
    End Sub

    Private Sub DrawThumb()
        Dim thumb = ThumbBounds()
        If thumb.IsEmpty Then Return
        Using g = Graphics.FromHwnd(Handle)
            Draw.ScrollThumb(g, thumb, _isHot, _grip >= 0)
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

        <DllImport("user32.dll")>
        Friend Shared Function GetClientRect(window As IntPtr, ByRef area As Area) As Boolean
        End Function

        <DllImport("user32.dll")>
        Friend Shared Function InvalidateRect(window As IntPtr, area As IntPtr, wipes As Boolean) As Boolean
        End Function

        <DllImport("user32.dll", EntryPoint:="InvalidateRect")>
        Friend Shared Function InvalidateArea(window As IntPtr, ByRef area As Area, wipes As Boolean) As Boolean
        End Function

        <DllImport("user32.dll")>
        Friend Shared Function GetCapture() As IntPtr
        End Function

        <DllImport("user32.dll")>
        Friend Shared Function SetCapture(window As IntPtr) As IntPtr
        End Function

        <DllImport("user32.dll")>
        Friend Shared Function ReleaseCapture() As Boolean
        End Function
    End Class
End Class
