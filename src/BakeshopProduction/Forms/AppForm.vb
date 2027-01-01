Imports System.Drawing
Imports System.Runtime.InteropServices
Imports System.Windows.Forms

''' <summary>A main window of the app: opens maximized, scales with the display, and has no Windows title bar.
''' It is still a normal window: dragging, snapping, double-click and resizing work as usual.</summary>
Public Class AppForm
    Inherits Form

    Private Const CalcSizeMessage As Integer = &H83
    Private Const PositionChangedMessage As Integer = &H47
    Private Const HitTestMessage As Integer = &H84
    Private Const HitClient As Integer = 1
    Private Const HitCaption As Integer = 2
    Private Const HitTop As Integer = 12
    ' A window that covers the whole screen would stop a self-hiding taskbar from sliding up
    Private Const TaskbarEdge As Integer = 2

    Private _ignoreBounds As Boolean

    Public Sub New()
        AutoScaleMode = AutoScaleMode.None
        Font = Theme.BodyFont
        BackColor = Theme.Back
        MinimumSize = New Size(1000, 640)
        ClientSize = New Size(1200, 700)
        StartPosition = FormStartPosition.CenterScreen
        WindowState = FormWindowState.Maximized
        Using file = GetType(AppForm).Assembly.GetManifestResourceStream("app.ico")
            Icon = New Icon(file)
        End Using
    End Sub

    ''' <summary>Call it once, after the last control is added.</summary>
    Protected Sub ScaleToDisplay()
        Theme.ScaleOnce(Me)
        ' On a small screen with a large display setting, the window must still fit
        Dim room = Screen.PrimaryScreen.WorkingArea.Size
        MinimumSize = New Size(Math.Min(MinimumSize.Width, room.Width), Math.Min(MinimumSize.Height, room.Height))
        Size = New Size(Math.Min(Width, room.Width), Math.Min(Height, room.Height))
    End Sub

    ''' <summary>Free places in the top bar, in window coordinates. The window can be dragged there.</summary>
    Protected Overridable Function IsCaption(point As Point) As Boolean
        Return False
    End Function

    Protected Overrides Sub WndProc(ByRef m As Message)
        Select Case m.Msg
            Case CalcSizeMessage
                If m.WParam = IntPtr.Zero Then Exit Select
                CalcClientSize(m)
                Return
            Case PositionChangedMessage
                _ignoreBounds = True
                MyBase.WndProc(m)
                _ignoreBounds = False
                Return
            Case HitTestMessage
                MyBase.WndProc(m)
                If m.Result.ToInt64() <> HitClient Then Return
                Dim place = BitConverter.GetBytes(m.LParam.ToInt64())
                Dim point = PointToClient(New Point(BitConverter.ToInt16(place, 0), BitConverter.ToInt16(place, 2)))
                If WindowState = FormWindowState.Normal AndAlso point.Y < Theme.Px(6) Then
                    m.Result = New IntPtr(HitTop)
                ElseIf IsCaption(point) Then
                    m.Result = New IntPtr(HitCaption)
                End If
                Return
        End Select
        MyBase.WndProc(m)
    End Sub

    ' Windows takes room for its frame on all sides. We give back only the top, where the title bar would be.
    Private Sub CalcClientSize(ByRef m As Message)
        Dim top = Marshal.ReadInt32(m.LParam, 4)
        MyBase.WndProc(m)
        If NativeMethods.IsZoomed(Handle) Then
            ' A maximized window is a little larger than the screen
            top += NativeMethods.GetSystemMetrics(33) + NativeMethods.GetSystemMetrics(92)
            Marshal.WriteInt32(m.LParam, 4, top)
            LeaveTaskbarEdge(m.LParam)
        Else
            Marshal.WriteInt32(m.LParam, 4, top)
        End If
    End Sub

    Private Sub LeaveTaskbarEdge(client As IntPtr)
        Dim monitor = Screen.FromHandle(Handle).Bounds
        For edge = 0 To 3
            Dim data As New NativeMethods.AppBarData With {
                .Size = Marshal.SizeOf(GetType(NativeMethods.AppBarData)), .Edge = edge,
                .Left = monitor.Left, .Top = monitor.Top, .Right = monitor.Right, .Bottom = monitor.Bottom}
            If NativeMethods.SHAppBarMessage(11, data) = IntPtr.Zero Then Continue For
            ' Left and top move in, right and bottom move back
            Dim offset = edge * 4
            Marshal.WriteInt32(client, offset, Marshal.ReadInt32(client, offset) + If(edge < 2, TaskbarEdge, -TaskbarEdge))
        Next
    End Sub

    ' Windows brings back the right size by itself. Windows Forms would add the height of a title bar each time.
    Protected Overrides Sub SetBoundsCore(x As Integer, y As Integer, width As Integer, height As Integer, specified As BoundsSpecified)
        If Not _ignoreBounds Then MyBase.SetBoundsCore(x, y, width, height, specified)
    End Sub

    Private NotInheritable Class NativeMethods
        Private Sub New()
        End Sub

        <StructLayout(LayoutKind.Sequential)>
        Friend Structure AppBarData
            Public Size As Integer
            Public Window As IntPtr
            Public Callback As Integer
            Public Edge As Integer
            Public Left As Integer
            Public Top As Integer
            Public Right As Integer
            Public Bottom As Integer
            Public Param As IntPtr
        End Structure

        <DllImport("user32.dll")>
        Friend Shared Function IsZoomed(window As IntPtr) As <MarshalAs(UnmanagedType.Bool)> Boolean
        End Function

        <DllImport("user32.dll")>
        Friend Shared Function GetSystemMetrics(index As Integer) As Integer
        End Function

        <DllImport("shell32.dll")>
        Friend Shared Function SHAppBarMessage(message As Integer, ByRef data As AppBarData) As IntPtr
        End Function
    End Class
End Class
