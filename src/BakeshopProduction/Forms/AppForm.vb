Imports System.Drawing
Imports System.Windows.Forms

''' <summary>A main window of the app: opens maximized and scales with the display.</summary>
Public Class AppForm
    Inherits Form

    Public Sub New()
        AutoScaleDimensions = New SizeF(96, 96)
        AutoScaleMode = AutoScaleMode.Dpi
        Font = Theme.BodyFont
        BackColor = Theme.Back
        MinimumSize = New Size(1000, 640)
        ClientSize = New Size(1200, 700)
        StartPosition = FormStartPosition.CenterScreen
        WindowState = FormWindowState.Maximized
    End Sub
End Class
