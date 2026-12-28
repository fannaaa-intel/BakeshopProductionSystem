Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Runtime.InteropServices
Imports System.Windows.Forms

''' <summary>Two arrows in a circle in the top bar. They turn while the numbers are read, and the words beside them say how fresh the page is.
''' It is only a sign, not a button: the app refreshes by itself. The mouse goes through it, so the window can be dragged there.</summary>
Public Class RefreshSign
    Inherits Control

    ''' <summary>One turn. A shorter reading still shows a whole turn, or nobody would see it.</summary>
    Private Const TurnMs As Integer = 900

    Private ReadOnly _timer As New Timer With {.Interval = 15}
    Private _start As Date
    Private _angle As Single
    Private _isReading As Boolean
    Private _isTurning As Boolean
    Private _isProblem As Boolean
    Private _words As String = ""

    Public Sub New()
        SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
        SetStyle(ControlStyles.Selectable, False)
        TabStop = False
        AccessibleRole = AccessibleRole.StaticText
        AddHandler _timer.Tick, AddressOf Turn
        FitWidth()
    End Sub

    Protected Overrides Sub WndProc(ByRef m As Message)
        MyBase.WndProc(m)
        If m.Msg = &H84 Then m.Result = New IntPtr(-1)
    End Sub

    ''' <summary>The numbers are being read.</summary>
    Public Sub ShowReading()
        _isReading = True
        If Not _isTurning Then
            _isTurning = True
            _start = Date.UtcNow
            ' If Windows is set to show no animations, only the words change
            If NativeMethods.AreAnimationsOn() Then _timer.Start()
        End If
        ShowWords()
    End Sub

    ''' <summary>The reading is over. The arrows first finish their turn.</summary>
    Public Sub ShowDone()
        _isReading = False
        If Not _timer.Enabled Then StopTurning()
    End Sub

    ''' <summary>The words for when nothing is being read, for example "Updated 14:32".</summary>
    Public Sub SetState(words As String, isProblem As Boolean)
        _words = words
        _isProblem = isProblem
        ShowWords()
    End Sub

    Private Sub Turn(sender As Object, e As EventArgs)
        Dim turns = (Date.UtcNow - _start).TotalMilliseconds / TurnMs
        If Not _isReading AndAlso turns >= Math.Max(1, Math.Ceiling(_angle / 360.0F)) Then
            StopTurning()
            Return
        End If
        _angle = CSng(turns * 360)
        Invalidate()
    End Sub

    Private Sub StopTurning()
        _timer.Stop()
        _isTurning = False
        _angle = 0
        ShowWords()
    End Sub

    Private Sub ShowWords()
        ' A problem stays in view while the app tries again
        Text = If(_isTurning AndAlso Not _isProblem, "Refreshing", _words)
        AccessibleName = Text
        FitWidth()
        Invalidate()
    End Sub

    ' Never narrower than the usual words, so the top bar does not jump each time
    Private Sub FitWidth()
        Dim usual = Math.Max(Draw.Measure("Updated 00:00", Theme.SmallFont).Width, Draw.Measure("Refreshing", Theme.SmallFont).Width)
        Dim wanted = Math.Max(usual, Draw.Measure(Text, Theme.SmallFont).Width) + Theme.Px(50)
        If Width <> wanted Then Width = wanted
    End Sub

    ' The width is already in real pixels, so the form must not scale it a second time
    Protected Overrides Sub ScaleControl(factor As SizeF, specified As BoundsSpecified)
        MyBase.ScaleControl(factor, specified)
        FitWidth()
    End Sub

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        Dim g = e.Graphics
        g.Clear(Theme.Bar)
        If Text = "" Then Return
        Dim isBad = _isProblem
        ' Only a problem gets a coloured box. The usual state is quiet, so it does not look like a button.
        If isBad Then
            Dim high = Theme.Px(32)
            g.SmoothingMode = SmoothingMode.AntiAlias
            Using path = Draw.RoundedPath(New RectangleF(0.5F, (Height - high) / 2.0F, Width - 2, high), high / 2.0F), brush As New SolidBrush(Theme.ExpiringBack)
                g.FillPath(brush, path)
            End Using
        End If
        Draw.LoopIcon(g, New PointF(Theme.Px(19), Height / 2.0F), Theme.Px(6), _angle, If(isBad, Theme.ExpiringText, If(_isTurning, Theme.Accent, Theme.BarMuted)))
        Dim left = Theme.Px(34)
        TextRenderer.DrawText(g, Text, Theme.SmallFont, New Rectangle(left, 0, Width - left - Theme.Px(8), Height),
            If(isBad, Theme.ExpiringText, If(_isTurning, Theme.AccentText, Theme.BarMuted)), Draw.OneLine)
    End Sub

    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing Then _timer.Dispose()
        MyBase.Dispose(disposing)
    End Sub

    Private NotInheritable Class NativeMethods
        Private Sub New()
        End Sub

        <DllImport("user32.dll", EntryPoint:="SystemParametersInfoW")>
        Private Shared Function SystemParametersInfo(action As Integer, size As Integer, ByRef value As Integer, update As Integer) As <MarshalAs(UnmanagedType.Bool)> Boolean
        End Function

        ''' <summary>The choice "Animation effects" in the settings of Windows.</summary>
        Friend Shared Function AreAnimationsOn() As Boolean
            Dim isOn = 1
            Return Not SystemParametersInfo(&H1042, 0, isOn, 0) OrElse isOn <> 0
        End Function
    End Class
End Class
