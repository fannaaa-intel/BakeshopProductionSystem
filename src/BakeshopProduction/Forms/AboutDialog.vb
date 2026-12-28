Imports System.Drawing
Imports System.Windows.Forms

''' <summary>Both logos, the version and the photo credits that the photo licences ask for (database/SOURCES.md).</summary>
Public Class AboutDialog
    Inherits AppDialog

    Public Sub New()
        SuspendLayout()
        ClientSize = New Size(520, 430)
        ' BakeSync is the system, the other one is the shop that uses it
        Dim logos As New TableLayoutPanel With {.Dock = DockStyle.Top, .Height = 190, .ColumnCount = 2, .RowCount = 1}
        logos.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 58))
        logos.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 42))
        logos.Controls.Add(New LogoBox("logo-bakesync.png", "BakeSync") With {.Dock = DockStyle.Fill, .Margin = New Padding(0, 6, 12, 14)}, 0, 0)
        logos.Controls.Add(New LogoBox("logo-cjtens.png", "CJTEN'S Bakeshop") With {.Dock = DockStyle.Fill, .Margin = New Padding(12, 22, 0, 30)}, 1, 0)
        Dim version As New Label With {.Dock = DockStyle.Top, .Height = 24, .ForeColor = Theme.Muted, .Text = Application.ProductName & ", version " & Application.ProductVersion.Split("+"c)(0)}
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
        Controls.Add(logos)
        Controls.Add(buttons)
        AddTitle("About BakeSync")
        ResumeLayout(True)
        ActiveControl = closeButton
    End Sub
End Class
