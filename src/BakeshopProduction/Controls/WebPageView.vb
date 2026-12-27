Imports System.IO
Imports System.Threading.Tasks
Imports System.Windows.Forms
Imports Microsoft.Web.WebView2.Core
Imports Microsoft.Web.WebView2.WinForms

''' <summary>Shows one local web page and passes JSON messages both ways.</summary>
Public Class WebPageView
    Inherits UserControl

    Private Const HostName As String = "bakeshop.example"
    ' The product photos have their own name, because their folder is not inside Web
    Private Const PhotoHostName As String = "photos.bakeshop.example"
    ' Hidden until the page is ready, so there is no white flash
    Private _browser As WebView2 = NewBrowser()
    Private _restarts As Integer

    ''' <summary>A JSON message from the page. Never log it: it can hold a password.</summary>
    Public Event MessageReceived(json As String)

    ''' <summary>The browser part stopped and starts again. The page will say again that it is ready.</summary>
    Public Event Restarting()

    Private Shared Function NewBrowser() As WebView2
        Return New WebView2 With {.Dock = DockStyle.Fill, .Visible = False, .AllowExternalDrop = False}
    End Function

    Public Sub New()
        ResizeRedraw = True
        Controls.Add(_browser)
    End Sub

    ''' <summary>Opens a page from the Web folder. Throws WebView2RuntimeNotFoundException if the runtime is not installed.</summary>
    Public Async Function OpenAsync(page As String) As Task
        Dim userData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Bakeshop", "WebView2")
        Dim webFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Web")

        Dim runtime = Await CoreWebView2Environment.CreateAsync(Nothing, userData)
        Await _browser.EnsureCoreWebView2Async(runtime)

        Dim core = _browser.CoreWebView2
        With core.Settings
            .AreDefaultContextMenusEnabled = False
            .AreDevToolsEnabled = False
            .AreBrowserAcceleratorKeysEnabled = False
            .IsStatusBarEnabled = False
            .IsZoomControlEnabled = False
            .IsPinchZoomEnabled = False
            .IsSwipeNavigationEnabled = False
            .IsPasswordAutosaveEnabled = False
            .IsGeneralAutofillEnabled = False
            ' Lets a page mark a place where the window can be dragged
            .IsNonClientRegionSupportEnabled = True
        End With
        core.SetVirtualHostNameToFolderMapping(HostName, webFolder, CoreWebView2HostResourceAccessKind.Deny)
        core.SetVirtualHostNameToFolderMapping(PhotoHostName, Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images"),
                                               CoreWebView2HostResourceAccessKind.DenyCors)
        ' After an update, the old page must not come back from the cache
        Await core.Profile.ClearBrowsingDataAsync(CoreWebView2BrowsingDataKinds.DiskCache)

        AddHandler core.NavigationStarting, Sub(s, e) e.Cancel = Not IsOwnPage(e.Uri)
        AddHandler core.NewWindowRequested, Sub(s, e) e.Handled = True
        AddHandler core.PermissionRequested, Sub(s, e) e.State = CoreWebView2PermissionState.Deny
        AddHandler core.WebMessageReceived,
            Sub(s, e)
                If IsOwnPage(e.Source) Then RaiseEvent MessageReceived(e.WebMessageAsJson)
            End Sub
        AddHandler core.ProcessFailed,
            Sub(s, e)
                AppLog.Write($"ERROR Web page stopped: {e.ProcessFailedKind}")
                If e.ProcessFailedKind = CoreWebView2ProcessFailedKind.RenderProcessExited Then core.Reload()
                If e.ProcessFailedKind = CoreWebView2ProcessFailedKind.BrowserProcessExited Then BeginInvoke(New Action(Sub() Restart(page)))
            End Sub

        core.Navigate($"https://{HostName}/{page}")
    End Function

    ' Windows can stop the browser part, for example around sleep. Without this the page would stay empty.
    Private Async Sub Restart(page As String)
        If IsDisposed OrElse _restarts >= 5 Then Return
        _restarts += 1
        Try
            RaiseEvent Restarting()
            Controls.Remove(_browser)
            _browser.Dispose()
            _browser = NewBrowser()
            Controls.Add(_browser)
            Await OpenAsync(page)
        Catch ex As Exception
            AppLog.WriteError("Start the web page again", ex)
        End Try
    End Sub

    ''' <summary>Shows the page and gives it the keyboard. Call it when the page says it is ready.</summary>
    Public Sub Reveal()
        _browser.Visible = True
        FocusPage()
    End Sub

    Public Sub FocusPage()
        If _browser.Visible Then _browser.Focus()
    End Sub

    Public Sub Send(json As String)
        _browser.CoreWebView2.PostWebMessageAsJson(json)
    End Sub

    Private Shared Function IsOwnPage(address As String) As Boolean
        Dim uri As Uri = Nothing
        Return Uri.TryCreate(address, UriKind.Absolute, uri) AndAlso uri.Scheme = "https" AndAlso uri.Host = HostName
    End Function
End Class
