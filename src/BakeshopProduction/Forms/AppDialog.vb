Imports System.Drawing
Imports System.Runtime.InteropServices
Imports System.Windows.Forms

''' <summary>A small window in the look of the app: title and close button on top, no Windows title bar. Esc closes it.</summary>
Public Class AppDialog
    Inherits Form

    Private ReadOnly _title As New CaptionLabel With {.Dock = DockStyle.Fill, .Font = Theme.PanelTitleFont, .ForeColor = Theme.Text,
        .TextAlign = ContentAlignment.MiddleLeft, .UseMnemonic = False}

    Public Sub New()
        AutoScaleMode = AutoScaleMode.None
        Font = Theme.BodyFont
        BackColor = Theme.Surface
        FormBorderStyle = FormBorderStyle.None
        ShowInTaskbar = False
        StartPosition = FormStartPosition.CenterParent
        KeyPreview = True
        Padding = New Padding(Theme.PagePadding, 12, Theme.PagePadding, 20)
    End Sub

    ''' <summary>Call after adding the other controls: the title takes the room at the top.</summary>
    Protected Sub AddTitle(title As String)
        Text = title
        _title.Text = title
        Dim row As New CaptionPanel With {.Dock = DockStyle.Top, .Height = 44}
        Dim closeButton As New AppButton With {.Dock = DockStyle.Right, .Width = 36, .Icon = Icons.Close, .AccessibleName = "Close", .IsQuiet = True, .TabStop = False}
        AddHandler closeButton.Click, Sub() Close()
        row.Controls.Add(_title)
        row.Controls.Add(closeButton)
        Controls.Add(row)
    End Sub

    ''' <summary>Opens on top of a window, which goes dim behind it. Waits until it is closed.</summary>
    Public Function ShowOver(window As Form) As DialogResult
        Using shade As New Form With {.FormBorderStyle = FormBorderStyle.None, .ShowInTaskbar = False, .StartPosition = FormStartPosition.Manual,
                .BackColor = Theme.Side, .Opacity = 0.35, .Bounds = window.RectangleToScreen(window.ClientRectangle)}
            shade.Show(window)
            Return ShowDialog(shade)
        End Using
    End Function

    ' All controls are in the window now. Windows Forms puts it in the middle after this, with its new size.
    Protected Overrides Sub OnLoad(e As EventArgs)
        Theme.ScaleOnce(Me)
        MyBase.OnLoad(e)
    End Sub

    Protected Overrides Sub OnKeyDown(e As KeyEventArgs)
        If e.KeyCode = Keys.Escape AndAlso Not HasOpenList(Me) Then Close()
        MyBase.OnKeyDown(e)
    End Sub

    ' Esc closes an open list first, not the whole window
    Private Shared Function HasOpenList(parent As Control) As Boolean
        For Each part As Control In parent.Controls
            Dim list = TryCast(part, AppComboBox)
            If If(list Is Nothing, HasOpenList(part), list.IsOpen) Then Return True
        Next
        Return False
    End Function

    Protected Overrides ReadOnly Property CreateParams As CreateParams
        Get
            Const DropShadow = &H20000
            Dim p = MyBase.CreateParams
            p.ClassStyle = p.ClassStyle Or DropShadow
            Return p
        End Get
    End Property

    Protected Overrides Sub OnHandleCreated(e As EventArgs)
        MyBase.OnHandleCreated(e)
        ' Windows 11 rounds the corners. Windows 10 keeps them square.
        Dim round = 2
        Dim result = NativeMethods.DwmSetWindowAttribute(Handle, 33, round, 4)
    End Sub

    Protected Overrides Sub WndProc(ByRef m As Message)
        MyBase.WndProc(m)
        ' The title row lets the mouse through, so the window can be dragged there
        If m.Msg = &H84 AndAlso m.Result.ToInt64() = 1 Then
            Dim place = BitConverter.GetBytes(m.LParam.ToInt64())
            If PointToClient(New Point(BitConverter.ToInt16(place, 0), BitConverter.ToInt16(place, 2))).Y < Theme.Px(56) Then m.Result = New IntPtr(2)
        End If
    End Sub

    Private NotInheritable Class NativeMethods
        Private Sub New()
        End Sub

        <DllImport("dwmapi.dll")>
        Friend Shared Function DwmSetWindowAttribute(window As IntPtr, attribute As Integer, ByRef value As Integer, size As Integer) As Integer
        End Function
    End Class
End Class
