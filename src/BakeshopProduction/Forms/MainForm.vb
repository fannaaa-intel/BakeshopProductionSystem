Imports System.Collections.Generic
Imports System.Drawing
Imports System.Linq
Imports System.Threading.Tasks
Imports System.Windows.Forms

''' <summary>The main window: side menu, top bar, and one page at a time. Keeps the dashboard and the counts up to date.</summary>
Public Class MainForm
    Inherits AppForm

    Private Const RefreshMs As Integer = 30000
    Private Const ShopName As String = "Bakeshop"

    Private ReadOnly _user As UserAccount
    Private ReadOnly _services As AppServices
    Private ReadOnly _timer As New Timer With {.Interval = RefreshMs}

    Private ReadOnly _menu As New SideMenu(ShopName) With {.Dock = DockStyle.Left, .TabIndex = 0}
    Private ReadOnly _bar As New CaptionPanel With {.Dock = DockStyle.Top, .Height = Theme.BarHeight, .BackColor = Theme.Bar, .TabIndex = 2}
    Private ReadOnly _title As New CaptionLabel With {.Dock = DockStyle.Fill, .Font = Theme.PageTitleFont, .ForeColor = Theme.BarText,
        .TextAlign = ContentAlignment.MiddleLeft, .Padding = New Padding(21, 0, 0, 0), .UseMnemonic = False}
    Private ReadOnly _stale As New CaptionLabel With {.Dock = DockStyle.Right, .AutoSize = False, .Width = 340, .Font = Theme.SmallFont, .ForeColor = Theme.ExpiringText,
        .TextAlign = ContentAlignment.MiddleRight, .Visible = False}
    Private ReadOnly _pageArea As New Panel With {.Dock = DockStyle.Fill, .TabIndex = 1}
    Private ReadOnly _userButton As UserMenuButton
    Private ReadOnly _userMenu As New ContextMenuStrip With {.Renderer = New AppMenuRenderer(), .ShowImageMargin = False, .BackColor = Theme.Surface}

    Private ReadOnly _pages As New Dictionary(Of PageName, AppPage)
    Private ReadOnly _menuItems As New Dictionary(Of PageName, SideMenuItem)
    Private ReadOnly _dashboardPage As DashboardPage
    Private _current As AppPage
    Private _isRefreshing As Boolean
    Private _refreshAgain As Boolean
    Private _lastFailed As Boolean
    Private _freshAt As Date?
    Private _seenActivity As HashSet(Of String)

    ''' <summary>The user chose to sign out.</summary>
    Public Event SignOutRequested()

    Public Sub New(services As AppServices)
        Dim user = services.User
        _user = user
        _services = services
        _userButton = New UserMenuButton(user.FullName, user.RoleName)
        _dashboardPage = New DashboardPage(user)

        SuspendLayout()
        Text = "Bakeshop Production Management System"
        KeyPreview = True
        BuildMenu()
        BuildBar()
        Controls.Add(_pageArea)
        Controls.Add(_bar)
        Controls.Add(_menu)

        AddPage(PageName.Dashboard, _dashboardPage)
        ShowPage(New PageRequest With {.Page = PageName.Dashboard})
        ResumeLayout(True)

        AddHandler _dashboardPage.FindRequested, AddressOf FindProduction
        AddHandler _dashboardPage.RefreshRequested, AddressOf OnRefreshWanted
        AddHandler _timer.Tick, AddressOf OnTimer
    End Sub

    Public ReadOnly Property User As UserAccount
        Get
            Return _user
        End Get
    End Property

    Protected Overrides Sub OnLoad(e As EventArgs)
        MyBase.OnLoad(e)
        FitMenu()
    End Sub

    Protected Overrides Sub OnSizeChanged(e As EventArgs)
        MyBase.OnSizeChanged(e)
        If IsHandleCreated AndAlso WindowState <> FormWindowState.Minimized Then FitMenu()
    End Sub

    Private Sub FitMenu()
        _menu.SetNarrow(ClientSize.Width < Theme.Px(Theme.WideWindow))
    End Sub

    ' ---------- Building ----------

    Private Sub BuildMenu()
        AddMenuItem(PageName.Dashboard, Icons.Home, "Dashboard")
        AddMenuItem(PageName.Productions, Icons.List, "Productions")
        AddMenuItem(PageName.Bom, Icons.Book, "Bill of materials")
        AddMenuItem(PageName.Stock, Icons.Box, "Stock and expiry")
        AddMenuItem(PageName.Movements, Icons.Movements, "Stock movements")
        _menu.AddBottomItem(Icons.SignOut, "Sign out", Sub() RaiseEvent SignOutRequested())
    End Sub

    Private Sub AddMenuItem(page As PageName, icon As String, text As String)
        _menuItems.Add(page, _menu.AddItem(icon, text, Sub() ShowPage(New PageRequest With {.Page = page})))
    End Sub

    Private Sub BuildBar()
        Dim windowButtons As New WindowButtons With {.Dock = DockStyle.Right}
        Dim userHolder As New CaptionPanel With {.Dock = DockStyle.Right, .Width = _userButton.WantedWidth() + 12, .Padding = New Padding(0, 4, 12, 4)}
        _userButton.Dock = DockStyle.Fill
        userHolder.Controls.Add(_userButton)
        _bar.Controls.Add(_title)
        _bar.Controls.Add(_stale)
        _bar.Controls.Add(userHolder)
        _bar.Controls.Add(windowButtons)

        AddUserMenuItem(Icons.Info, "About", AddressOf ShowAbout)
        AddUserMenuItem(Icons.SignOut, "Sign out", Sub() RaiseEvent SignOutRequested())
        AddHandler _userButton.Click, Sub() _userMenu.Show(_userButton, New Point(_userButton.Width - _userMenu.Width, _userButton.Height + Theme.Px(4)))
    End Sub

    Private Sub AddUserMenuItem(icon As String, text As String, onClick As Action)
        Dim item As New ToolStripMenuItem(text) With {.AutoSize = False, .Size = New Size(Theme.Px(200), Theme.Px(40)), .Tag = icon}
        AddHandler item.Click, Sub() onClick()
        _userMenu.Items.Add(item)
    End Sub

    Private Function CreatePage(name As PageName) As AppPage
        Select Case name
            Case PageName.Productions : Return New ProductionsPage(_services.Productions, _user.CanEdit)
            Case PageName.NewProduction : Return New NewProductionPage(_services.Productions, _services.Boms)
            Case PageName.Bom : Return New BomPage(_services.Boms, _user.CanEdit)
            Case PageName.Stock : Return New StockPage(_services.Stock, _user.CanEdit)
            Case PageName.Movements : Return New StockMovementsPage(_services.Stock)
            Case Else : Throw New ArgumentOutOfRangeException(NameOf(name))
        End Select
    End Function

    Private Sub AddPage(name As PageName, page As AppPage)
        page.Visible = False
        _pages.Add(name, page)
        AddHandler page.OpenRequested, AddressOf ShowPage
        AddHandler page.DataChanged, AddressOf OnRefreshWanted
        _pageArea.Controls.Add(page)
    End Sub

    ' ---------- Pages ----------

    Private Sub ShowPage(request As PageRequest)
        If request.Page = PageName.NewProduction AndAlso Not _user.CanEdit Then
            Toast.Show(Me, ToastKind.Info, UserAccount.LookOnlyMessage)
            Return
        End If
        If Not _pages.ContainsKey(request.Page) Then AddPage(request.Page, CreatePage(request.Page))
        Dim page = _pages(request.Page)
        Dim previous = _current
        _current = page

        ' The new page is drawn on top before the old one goes, so nothing flashes in between
        page.Visible = True
        page.BringToFront()
        page.Open(request)
        If previous IsNot page Then
            page.Update()
            If previous IsNot Nothing Then previous.Visible = False
        End If

        _title.Text = page.Title
        _menu.SetCurrent(_menuItems(If(request.Page = PageName.NewProduction, PageName.Productions, request.Page)))
        ShowStale()
        If previous IsNot Nothing Then OnRefreshWanted()
    End Sub

    ''' <summary>Ctrl+F: the search of this page, or the search for a production.</summary>
    Private Sub FindProduction()
        If _current.FocusSearch() Then Return
        ShowPage(New PageRequest With {.Page = PageName.Productions})
        _current.FocusSearch()
    End Sub

    Private Sub ShowAbout()
        Using dialog As New AboutDialog()
            dialog.ShowOver(Me)
        End Using
    End Sub

    Protected Overrides Function ProcessCmdKey(ByRef msg As Message, keyData As Keys) As Boolean
        Select Case keyData
            Case Keys.F5
                OnRefreshWanted()
            Case Keys.Control Or Keys.N
                ShowPage(New PageRequest With {.Page = PageName.NewProduction})
            Case Keys.Control Or Keys.F
                FindProduction()
            Case Else
                Return MyBase.ProcessCmdKey(msg, keyData)
        End Select
        Return True
    End Function

    Protected Overrides Function IsCaption(point As Point) As Boolean
        Return point.Y < _bar.Height
    End Function

    ' ---------- Keeping the numbers fresh ----------

    Protected Overrides Async Sub OnShown(e As EventArgs)
        MyBase.OnShown(e)
        _timer.Start()
        Dim numbers = RefreshAsync()
        Try
            Await _dashboardPage.OpenWebPageAsync()
        Catch ex As Exception
            If Not IsDisposed Then AppErrors.Show(Me, ex, "Open the dashboard page")
        End Try
        Await numbers
    End Sub

    ' Also runs when the window comes back after the idle lock
    Protected Overrides Sub OnVisibleChanged(e As EventArgs)
        MyBase.OnVisibleChanged(e)
        If Not IsHandleCreated OrElse _seenActivity Is Nothing Then Return
        _timer.Enabled = Visible
        If Visible Then OnRefreshWanted()
    End Sub

    Private Sub OnTimer(sender As Object, e As EventArgs)
        If WindowState <> FormWindowState.Minimized Then OnRefreshWanted()
    End Sub

    Private Async Sub OnRefreshWanted()
        Await RefreshAsync()
    End Sub

    ''' <summary>Reads the numbers again. Pages call this after every change. Never throws.</summary>
    Public Async Function RefreshAsync() As Task
        If _isRefreshing Then
            _refreshAgain = True
            Return
        End If
        _isRefreshing = True
        Try
            Do
                _refreshAgain = False
                Await RefreshOnceAsync()
            Loop While _refreshAgain AndAlso Not IsDisposed
        Finally
            _isRefreshing = False
        End Try
    End Function

    Private Async Function RefreshOnceAsync() As Task
        If _current IsNot _dashboardPage Then Await _current.RefreshAsync()
        If IsDisposed Then Return
        Try
            Dim data = Await _services.Dashboard.GetAsync()
            If IsDisposed Then Return
            _lastFailed = False
            _freshAt = data.AsOf
            ShowStale()
            _menuItems(PageName.Productions).SetCount(data.Figures.InProgress, "in progress")
            _menuItems(PageName.Stock).SetCount(data.LotsToWatch, "lots expired or expiring soon")
            _dashboardPage.ShowData(data)
            TellCompleted(data)
        Catch ex As Exception
            If IsDisposed Then Return
            ' Every 30 seconds the same error would only fill the log
            If Not _lastFailed Then AppLog.WriteError("Refresh the dashboard", ex)
            _lastFailed = True
            ShowStale()
            _dashboardPage.ShowRefreshFailed()
        End Try
    End Function

    ' The dashboard says it in its own banner
    Private Sub ShowStale()
        Dim onlyThisPage = Not _lastFailed AndAlso _current.RefreshFailed
        _stale.Text = If(onlyThisPage, "Could not refresh this page.", If(_freshAt.HasValue, $"Could not refresh. Showing figures from {_freshAt.Value:HH:mm}.", "Could not load."))
        _stale.Visible = (_lastFailed OrElse onlyThisPage) AndAlso _current IsNot _dashboardPage
    End Sub

    ''' <summary>A message when somebody else completes a production.</summary>
    Private Sub TellCompleted(data As DashboardData)
        If _seenActivity IsNot Nothing Then
            Dim completed = data.Activity.Where(Function(a) a.Kind = "COMPLETED" AndAlso a.UserId <> _user.UserId AndAlso Not _seenActivity.Contains(a.Key))
            For Each item In completed.Take(3)
                Toast.Show(Me, ToastKind.Success, $"Production {item.Reference} completed")
            Next
        End If
        _seenActivity = New HashSet(Of String)(data.Activity.Select(Function(a) a.Key))
    End Sub

    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing Then
            _timer.Dispose()
            _userMenu.Dispose()
        End If
        MyBase.Dispose(disposing)
    End Sub
End Class
