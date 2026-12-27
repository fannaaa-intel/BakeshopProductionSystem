Imports System.IO
Imports System.Threading.Tasks
Imports System.Windows.Forms
Imports Microsoft.Web.WebView2.Core
Imports Microsoft.Web.WebView2.WinForms

''' <summary>Shows one local web page and passes JSON messages both ways.</summary>
Public Class WebPageView
    Inherits UserControl

    Private Const HostName As String = "bakeshop.example"
    ' Hidden until the page is ready, so there is no white flash
    Private ReadOnly _browser As New WebView2 With {.Dock = DockStyle.Fill, .Visible = False, .AllowExternalDrop = False}

    ''' <summary>A JSON message from the page. Never log it: it can hold a password.</summary>
    Public Event MessageReceived(json As String)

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
        End With
        core.SetVirtualHostNameToFolderMapping(HostName, webFolder, CoreWebView2HostResourceAccessKind.Deny)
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
            End Sub

        core.Navigate($"https://{HostName}/{page}")
    End Function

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
