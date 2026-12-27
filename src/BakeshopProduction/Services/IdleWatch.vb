Imports System.Diagnostics
Imports System.Runtime.InteropServices
Imports System.Windows.Forms

''' <summary>Tells when nobody has used the app for a while. Mouse and keyboard count only while the app is in front.
''' Asking Windows also covers the web pages, whose clicks never reach Windows Forms.</summary>
Public NotInheritable Class IdleWatch
    Implements IDisposable

    Private ReadOnly _timer As New Timer With {.Interval = 1000}
    Private ReadOnly _limit As TimeSpan
    Private ReadOnly _processId As Integer = Process.GetCurrentProcess().Id
    Private _lastUse As Date

    Public Event Idle()

    Public Sub New(limit As TimeSpan)
        _limit = limit
        AddHandler _timer.Tick, AddressOf Check
    End Sub

    Public Sub Start()
        _lastUse = Date.UtcNow
        _timer.Start()
    End Sub

    Public Sub [Stop]()
        _timer.Stop()
    End Sub

    Private Sub Check(sender As Object, e As EventArgs)
        Dim owner As Integer = 0
        Dim thread = NativeMethods.GetWindowThreadProcessId(NativeMethods.GetForegroundWindow(), owner)
        If owner = _processId Then
            Dim info As New NativeMethods.LastInput With {.Size = Marshal.SizeOf(GetType(NativeMethods.LastInput))}
            If NativeMethods.GetLastInputInfo(info) Then
                ' Windows counts in milliseconds and starts again at zero after 49 days
                Dim ago = (CLng(NativeMethods.GetTickCount()) - info.Time) And &HFFFFFFFFL
                Dim used = Date.UtcNow.AddMilliseconds(-ago)
                If used > _lastUse Then _lastUse = used
            End If
        End If
        If Date.UtcNow - _lastUse < _limit Then Return
        _timer.Stop()
        RaiseEvent Idle()
    End Sub

    Public Sub Dispose() Implements IDisposable.Dispose
        _timer.Dispose()
    End Sub

    Private NotInheritable Class NativeMethods
        Private Sub New()
        End Sub

        <StructLayout(LayoutKind.Sequential)>
        Friend Structure LastInput
            Public Size As Integer
            Public Time As UInteger
        End Structure

        <DllImport("user32.dll")>
        Friend Shared Function GetForegroundWindow() As IntPtr
        End Function

        <DllImport("user32.dll")>
        Friend Shared Function GetWindowThreadProcessId(window As IntPtr, ByRef processId As Integer) As Integer
        End Function

        <DllImport("user32.dll")>
        Friend Shared Function GetLastInputInfo(ByRef info As LastInput) As <MarshalAs(UnmanagedType.Bool)> Boolean
        End Function

        <DllImport("kernel32.dll")>
        Friend Shared Function GetTickCount() As UInteger
        End Function
    End Class
End Class
