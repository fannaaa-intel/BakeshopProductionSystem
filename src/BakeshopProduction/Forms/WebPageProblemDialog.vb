Imports System.ComponentModel
Imports System.Diagnostics
Imports System.Drawing
Imports System.Windows.Forms

''' <summary>A normal window for when the login page cannot open: WebView2 is missing, or something else went wrong.</summary>
Public Class WebPageProblemDialog
    Inherits Form

    ' Microsoft's own address for the small WebView2 installer
    Private Const DownloadAddress As String = "https://go.microsoft.com/fwlink/p/?LinkId=2124703"

    Public Sub New(isMissing As Boolean)
        SuspendLayout()
        AutoScaleDimensions = New SizeF(96, 96)
        AutoScaleMode = AutoScaleMode.Dpi
        Text = "Bakeshop"
        Font = Theme.BodyFont
        BackColor = Theme.Surface
        FormBorderStyle = FormBorderStyle.FixedDialog
        MaximizeBox = False
        MinimizeBox = False
        ShowInTaskbar = False
        StartPosition = FormStartPosition.CenterParent
        ClientSize = New Size(480, 232)
        Padding = New Padding(Theme.PagePadding)

        Dim title As New Label With {.Dock = DockStyle.Top, .Height = 36, .Font = Theme.PanelTitleFont, .ForeColor = Theme.Text}
        Dim body As New Label With {.Dock = DockStyle.Fill, .ForeColor = Theme.Text}
        If isMissing Then
            title.Text = "One Windows part is missing"
            body.Text = "The sign-in page needs Microsoft Edge WebView2, a free part of Windows from Microsoft." &
                Environment.NewLine & Environment.NewLine & "Get it, install it, then open Bakeshop again."
        Else
            title.Text = "The sign-in page did not open"
            body.Text = "Close Bakeshop and open it again. If it still does not work, ask your administrator."
        End If

        Dim buttons As New FlowLayoutPanel With {.Dock = DockStyle.Bottom, .Height = 40, .FlowDirection = FlowDirection.RightToLeft}
        Dim closeButton As New AppButton With {.Text = "Close", .AutoSize = True, .DialogResult = DialogResult.Cancel, .Margin = New Padding(8, 4, 0, 0)}
        If isMissing Then
            Dim getButton As New AppButton With {.Text = "Get it from Microsoft", .Kind = ButtonKind.Primary, .AutoSize = True, .Margin = New Padding(8, 4, 0, 0)}
            AddHandler getButton.Click, AddressOf OpenDownload
            buttons.Controls.Add(getButton)
            AcceptButton = getButton
        Else
            closeButton.Kind = ButtonKind.Primary
            AcceptButton = closeButton
        End If
        buttons.Controls.Add(closeButton)
        CancelButton = closeButton

        Controls.Add(body)
        Controls.Add(title)
        Controls.Add(buttons)
        ResumeLayout(True)
    End Sub

    Private Sub OpenDownload(sender As Object, e As EventArgs)
        Try
            Process.Start(DownloadAddress)
        Catch ex As Win32Exception
            AppErrors.Show(Me, ex, "Open the WebView2 download")
        End Try
    End Sub
End Class
