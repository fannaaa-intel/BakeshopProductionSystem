Imports System.Drawing
Imports System.Windows.Forms

''' <summary>The main window. Empty for now: the menu and the dashboard come in Phase 4.</summary>
Public Class MainForm
    Inherits AppForm

    Public Sub New(user As UserAccount)
        SuspendLayout()
        Text = "Bakeshop Production Management System"
        Padding = New Padding(Theme.PagePadding)
        Dim role As New Label With {.Dock = DockStyle.Top, .AutoSize = True, .ForeColor = Theme.Muted, .Text = user.RoleName}
        Dim name As New Label With {.Dock = DockStyle.Top, .AutoSize = True, .Font = Theme.PageTitleFont, .ForeColor = Theme.Text,
            .Text = user.FullName, .UseMnemonic = False}
        Controls.Add(role)
        Controls.Add(name)
        ResumeLayout(True)
    End Sub
End Class
