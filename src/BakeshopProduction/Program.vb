Imports System.Windows.Forms

Public Module Program
    <STAThread>
    Public Sub Main()
        Application.EnableVisualStyles()
        Application.SetCompatibleTextRenderingDefault(False)
        AppErrors.CatchEverything()
#If DEBUG Then
        Application.Run(New GalleryForm())
#Else
        MessageBox.Show("This version has no screens yet.", Application.ProductName)
#End If
    End Sub
End Module
