Imports System.Drawing
Imports System.Windows.Forms

''' <summary>Name, version and the photo credits that the photo licences ask for (database/SOURCES.md).</summary>
Public Class AboutDialog
    Inherits AppDialog

    Public Sub New()
        SuspendLayout()
        ClientSize = New Size(480, 264)
        Dim version As New Label With {.Dock = DockStyle.Top, .Height = 24, .ForeColor = Theme.Muted, .Text = "Version " & Application.ProductVersion.Split("+"c)(0)}
        Dim credits As New Label With {.Dock = DockStyle.Fill, .Font = Theme.SmallFont, .ForeColor = Theme.Text, .Padding = New Padding(0, 14, 0, 0), .UseMnemonic = False,
            .Text = "Product photos from Wikimedia Commons:" & Environment.NewLine &
                "Mamon by BrokenSphere, licence CC BY-SA 3.0" & Environment.NewLine &
                "Pandesal, ensaymada, Spanish bread and monay by Obsidian Soul, CC0 1.0" & Environment.NewLine &
                "All other photos come from the shop."}
        Dim buttons As New FlowLayoutPanel With {.Dock = DockStyle.Bottom, .Height = 40, .FlowDirection = FlowDirection.RightToLeft}
        Dim closeButton As New AppButton With {.Text = "Close", .Kind = ButtonKind.Primary, .AutoSize = True, .DialogResult = DialogResult.Cancel, .Margin = New Padding(8, 4, 0, 0)}
        buttons.Controls.Add(closeButton)
        AcceptButton = closeButton
        CancelButton = closeButton
        Controls.Add(credits)
        Controls.Add(version)
        Controls.Add(buttons)
        AddTitle(Application.ProductName)
        ResumeLayout(True)
        ActiveControl = closeButton
    End Sub
End Class
