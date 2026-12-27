Imports System.Configuration
Imports System.Globalization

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

    ''' <summary>How long without mouse or keyboard before the app asks to sign in again. 15 minutes if nothing else is set.</summary>
    Public Shared ReadOnly Property LockAfter As TimeSpan
        Get
            Dim minutes As Double
            Dim text = ConfigurationManager.AppSettings("LockAfterMinutes")
            If Not Double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, minutes) OrElse minutes <= 0 Then minutes = 15
            Return TimeSpan.FromMinutes(minutes)
        End Get
    End Property
End Class
