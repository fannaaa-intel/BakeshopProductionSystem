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

    ''' <summary>The folder with mysql.exe and mysqldump.exe.</summary>
    Public Shared ReadOnly Property MySqlBinFolder As String
        Get
            Return TextOr("MySqlBinFolder", "C:\xampp\mysql\bin")
        End Get
    End Property

    ''' <summary>The same folder as database/backup.ps1 uses.</summary>
    Public Shared ReadOnly Property BackupFolder As String
        Get
            Return TextOr("BackupFolder", "C:\BakeshopBackup")
        End Get
    End Property

    ''' <summary>A MySQL login file for backups, or empty for root without a password (INSTALL.md).</summary>
    Public Shared ReadOnly Property BackupLoginFile As String
        Get
            Return TextOr("BackupLoginFile", "")
        End Get
    End Property

    Private Shared Function TextOr(key As String, usual As String) As String
        Dim value = ConfigurationManager.AppSettings(key)
        Return If(String.IsNullOrWhiteSpace(value), usual, value.Trim())
    End Function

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
