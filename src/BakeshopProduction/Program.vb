Imports System.Linq
Imports System.Windows.Forms

Public Module Program
    <STAThread>
    Public Sub Main(args As String())
        Application.EnableVisualStyles()
        Application.SetCompatibleTextRenderingDefault(False)
        AppErrors.CatchEverything()
#If DEBUG Then
        If args.Contains("--gallery") Then
            Application.Run(New GalleryForm())
            Return
        End If
#End If
        Application.Run(New AppSession())
    End Sub
End Module
