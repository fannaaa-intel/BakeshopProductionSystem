Imports System.Configuration

''' <summary>Values from App.config.</summary>
Public NotInheritable Class AppSettings
    Private Sub New()
    End Sub

    Public Shared ReadOnly Property ConnectionString As String
        Get
            Dim entry = ConfigurationManager.ConnectionStrings("Bakeshop")
            If entry Is Nothing OrElse String.IsNullOrWhiteSpace(entry.ConnectionString) Then
                Throw New ConfigurationErrorsException("The connection string 'Bakeshop' is missing from the config file.")
            End If
            Return entry.ConnectionString
        End Get
    End Property
End Class
