Imports System.Threading.Tasks
Imports System.Windows.Forms

''' <summary>The one place that turns an error into a message for the user.</summary>
Public NotInheritable Class AppErrors
    Public Const FriendlyMessage As String =
        "This did not work. Nothing was changed. Try again, or ask your administrator."

    Private Sub New()
    End Sub

    ''' <summary>A broken rule is shown as it is. Anything else goes to the log, and the user sees the friendly message.</summary>
    Public Shared Function MessageFor(ex As Exception, where As String) As String
        Dim rule = TryCast(ex, BusinessException)
        If rule IsNot Nothing Then Return rule.Message
        AppLog.WriteError(where, ex)
        Return FriendlyMessage
    End Function

    ''' <summary>The same for a page that could not get its data.</summary>
    Public Shared Function LoadMessageFor(ex As Exception, where As String) As String
        Dim message = MessageFor(ex, where)
        Return If(TypeOf ex Is BusinessException, message, "This page could not load. Try again, or ask your administrator.")
    End Function

    ''' <summary>Shows the message on the window that holds this control.</summary>
    Public Shared Sub Show(anchor As Control, ex As Exception, where As String)
        Dim message = MessageFor(ex, where)
        If anchor?.FindForm() Is Nothing Then
            MessageBox.Show(message, Application.ProductName, MessageBoxButtons.OK, MessageBoxIcon.Warning)
        Else
            Toast.Show(anchor, ToastKind.Error, message)
        End If
    End Sub

    ''' <summary>Catches everything that a page did not catch itself. Call once, before the first window opens.</summary>
    Public Shared Sub CatchEverything()
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException)
        AddHandler Application.ThreadException,
            Sub(s, e) Show(Form.ActiveForm, e.Exception, "Not caught in a window")
        AddHandler AppDomain.CurrentDomain.UnhandledException,
            Sub(s, e) AppLog.Write("ERROR The app stopped" & Environment.NewLine & Convert.ToString(e.ExceptionObject))
        AddHandler TaskScheduler.UnobservedTaskException,
            Sub(s, e)
                AppLog.WriteError("Not caught in a background task", e.Exception)
                e.SetObserved()
            End Sub
    End Sub
End Class
