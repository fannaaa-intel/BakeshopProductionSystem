Imports System.Collections.Generic
Imports System.Drawing
Imports System.Linq
Imports System.Threading.Tasks
Imports System.Windows.Forms

''' <summary>The main window: side menu, top bar, and one page at a time. Keeps the dashboard and the counts up to date.</summary>
Public Class MainForm
    Inherits AppForm

    Private Const RefreshMs As Integer = 30000
    ''' <summary>After a failed reading the app tries again sooner, so nobody has to press anything.</summary>
    Private Const RetryMs As Integer = 5000

    Private ReadOnly _user As UserAccount
    Private ReadOnly _services As AppServices
    Private ReadOnly _timer As New Timer With {.Interval = RefreshMs}

    Private ReadOnly _menu As New SideMenu("Bakeshop") With {.Dock = DockStyle.Left, .TabIndex = 0}
    Private ReadOnly _bar As New CaptionPanel With {.Dock = DockStyle.Top, .Height = Theme.BarHeight, .BackColor = Theme.Bar, .TabIndex = 2}
    Private ReadOnly _title As New CaptionLabel With {.Dock = DockStyle.Top, .Height = 33, .Font = Theme.PageTitleFont, .ForeColor = Theme.BarText,
        .TextAlign = ContentAlignment.BottomLeft, .UseMnemonic = False}
    Private ReadOnly _subtitle As New CaptionLabel With {.Dock = DockStyle.Fill, .Font = Theme.SmallFont, .ForeColor = Theme.BarMuted, .Padding = New Padding(1, 0, 0, 0),
        .TextAlign = ContentAlignment.TopLeft, .UseMnemonic = False, .AutoEllipsis = True}
    ''' <summary>The turning arrows on every page: says when the numbers are read, and from when they are.</summary>
    Private ReadOnly _refresh As New RefreshSign With {.Dock = DockStyle.Right}
    Private ReadOnly _pageArea As New Panel With {.Dock = DockStyle.Fill, .TabIndex = 1}
    Private ReadOnly _userButton As UserMenuButton
    Private ReadOnly _userMenu As New ContextMenuStrip With {.Renderer = New AppMenuRenderer(), .ShowImageMargin = False, .BackColor = Theme.Surface}

    Private ReadOnly _pages As New Dictionary(Of PageName, AppPage)
    Private ReadOnly _menuItems As New Dictionary(Of PageName, SideMenuItem)
    ''' <summary>One line under the title that says what the page is for.</summary>
    Private ReadOnly _about As New Dictionary(Of PageName, String)
    Private _productionGroup As SideMenuItem
    Private _inventoryGroup As SideMenuItem
    Private ReadOnly _dashboardPage As DashboardPage
    Private _current As AppPage
    Private _isRefreshing As Boolean
    Private _refreshAgain As Boolean
    Private _lastFailed As Boolean
    Private _freshAt As Date?
    Private _wasMinimized As Boolean
    Private _seenCompleted As HashSet(Of Integer)

    ''' <summary>The user chose to sign out.</summary>
    Public Event SignOutRequested()

    Public Sub New(services As AppServices)
        Dim user = services.User
        _user = user
        _services = services
        _userButton = New UserMenuButton(user.FullName, user.RoleName)
        _dashboardPage = New DashboardPage(user)

        SuspendLayout()
        Text = "BakeSync"
        KeyPreview = True
        BuildMenu()
        BuildBar()
        Controls.Add(_pageArea)
        Controls.Add(New Panel With {.Dock = DockStyle.Top, .Height = 1, .BackColor = Theme.Line})
        Controls.Add(_bar)
        Controls.Add(_menu)
        ' Before the first page: each page is scaled by itself when it is added
        ScaleToDisplay()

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
        ' Nothing is read while the window is down, so it is read at once when it comes back
        Dim isDown = WindowState = FormWindowState.Minimized
        If _wasMinimized AndAlso Not isDown AndAlso Visible Then OnRefreshWanted()
        _wasMinimized = isDown
    End Sub

    Private Sub FitMenu()
        _menu.SetNarrow(ClientSize.Width < Theme.Px(Theme.WideWindow))
    End Sub

    ' ---------- Building ----------

    Private Sub BuildMenu()
        AddMenuItem(PageName.Dashboard, Icons.Home, "Dashboard", "What happens in the bakeshop today")
        _productionGroup = AddMenuGroup(PageName.Productions, Icons.Production, "Production")
        AddMenuItem(PageName.Productions, Icons.List, "Production list", "Every bake: planned, in progress and done", _productionGroup)
        If _user.CanEdit Then AddMenuItem(PageName.NewProduction, Icons.Add, "New production", "Choose a product, type the pieces and check the materials", _productionGroup)
        AddMenuItem(PageName.Orders, Icons.Cart, "Orders", "What customers ordered and when they need it")
        _inventoryGroup = AddMenuGroup(PageName.StockManagement, Icons.Box, "Inventory")
        AddMenuItem(PageName.StockManagement, Icons.StockCheck, "Stock management", "Put stock in, take it out, and correct a wrong count", _inventoryGroup)
        AddMenuItem(PageName.Ingredients, Icons.Ingredients, "Ingredients", "What is in the storeroom, and what runs low", _inventoryGroup)
        AddMenuItem(PageName.Stock, Icons.Calendar, "Stock and expiry", "Every lot with its expiry date", _inventoryGroup)
        AddMenuItem(PageName.Movements, Icons.Movements, "Stock movements", "Everything that came in and went out", _inventoryGroup)
        Dim products = AddMenuGroup(PageName.Products, Icons.Shop, "Products")
        AddMenuItem(PageName.Products, Icons.Tag, "Products and prices", "What the shop sells, with price and stock", products)
        AddMenuItem(PageName.Bom, Icons.Book, "Bill of materials", "The recipe of each product", products)
        AddMenuItem(PageName.Reports, Icons.Report, "Reports", "Figures for any days, ready for Excel")
        If _user.IsAdmin Then
            Dim settings = AddMenuGroup(PageName.Users, Icons.Settings, "Settings")
            AddMenuItem(PageName.Users, Icons.People, "Users", "Who may sign in, and what they may do", settings)
            AddMenuItem(PageName.Company, Icons.Company, "Company information", "The name and address of the shop", settings)
            AddMenuItem(PageName.SystemLog, Icons.History, "System logs", "Who did what, and when", settings)
            AddMenuItem(PageName.Backup, Icons.Backup, "Backup and restore", "Keep a safe copy of all data", settings)
        End If
        _menu.AddBottomItem(Icons.SignOut, "Sign out", Sub() RaiseEvent SignOutRequested())
    End Sub

    Private Sub AddMenuItem(page As PageName, icon As String, text As String, about As String, Optional group As SideMenuItem = Nothing)
        _about.Add(page, about)
        _menuItems.Add(page, _menu.AddItem(icon, text, Sub() ShowPage(New PageRequest With {.Page = page}), group))
    End Sub

    ''' <summary>A line that opens its first page and shows the lines below it.</summary>
    Private Function AddMenuGroup(firstPage As PageName, icon As String, text As String) As SideMenuItem
        Return _menu.AddItem(icon, text, Sub() ShowPage(New PageRequest With {.Page = firstPage}))
    End Function

    Private Sub BuildBar()
        Dim windowButtons As New WindowButtons With {.Dock = DockStyle.Right}
        Dim userHolder As New CaptionPanel With {.Dock = DockStyle.Right, .Width = _userButton.WantedWidth() + 12, .Padding = New Padding(0, 4, 12, 4)}
        _userButton.Dock = DockStyle.Fill
        userHolder.Controls.Add(_userButton)
        Dim heading As New CaptionPanel With {.Dock = DockStyle.Fill, .Padding = New Padding(21, 0, 0, 0)}
        heading.Controls.Add(_subtitle)
        heading.Controls.Add(_title)
        _bar.Controls.Add(heading)
        _bar.Controls.Add(_refresh)
        _bar.Controls.Add(New CaptionPanel With {.Dock = DockStyle.Right, .Width = 8})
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
            Case PageName.NewProduction : Return New NewProductionPage(_services.Productions, _services.Boms, _services.Orders)
            Case PageName.Orders : Return New OrdersPage(_services.Orders, _services.Items, _user.CanEdit)
            Case PageName.StockManagement : Return New StockManagementPage(_services.Items, _services.Stock, _user)
            Case PageName.Ingredients : Return New IngredientsPage(_services.Items, _services.Stock, _user)
            Case PageName.Products : Return New ProductsPage(_services.Items, _user)
            Case PageName.Reports : Return New ReportsPage(_services.Reports)
            Case PageName.Users : Return New UsersPage(_services.Settings, _user)
            Case PageName.Company : Return New CompanyPage(_services.Settings)
            Case PageName.SystemLog : Return New SystemLogPage(_services.Settings)
            Case PageName.Backup
                Dim page As New BackupPage(_services.Backups)
                AddHandler page.Restored, Sub() RaiseEvent SignOutRequested()
                Return page
            Case PageName.Bom : Return New BomPage(_services.Boms, _user.CanEdit)
            Case PageName.Stock : Return New StockPage(_services.Stock, _user.CanEdit)
            Case PageName.Movements : Return New StockMovementsPage(_services.Stock)
            Case Else : Throw New ArgumentOutOfRangeException(NameOf(name))
        End Select
    End Function

    Private Sub AddPage(name As PageName, page As AppPage)
        page.Visible = False
        Theme.ScaleOnce(page)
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
        _subtitle.Text = _about(request.Page)
        _menu.SetCurrent(_menuItems(request.Page))
        ShowFreshness()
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
                If Not _current.StartNew() Then ShowPage(New PageRequest With {.Page = PageName.NewProduction})
            Case Keys.Control Or Keys.S
                _current.SaveNow()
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
        If Not IsHandleCreated OrElse _seenCompleted Is Nothing Then Return
        _timer.Enabled = Visible
        If Visible Then OnRefreshWanted()
    End Sub

    Private Sub OnTimer(sender As Object, e As EventArgs)
        ' A slow reading must not ask for the next one: the app would never stop reading
        If WindowState <> FormWindowState.Minimized AndAlso Not _isRefreshing Then OnRefreshWanted()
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
        _refresh.ShowReading()
        Try
            Do
                _refreshAgain = False
                Await RefreshOnceAsync()
            Loop While _refreshAgain AndAlso Not IsDisposed
        Finally
            _isRefreshing = False
            If Not IsDisposed Then
                _refresh.ShowDone()
                PlanNext()
            End If
        End Try
    End Function

    ' The time counts from the end of this reading, also after a change or F5
    Private Sub PlanNext()
        _timer.Interval = If(_lastFailed OrElse _current.RefreshFailed, RetryMs, RefreshMs)
        If Not _timer.Enabled Then Return
        _timer.Stop()
        _timer.Start()
    End Sub

    Private Async Function RefreshOnceAsync() As Task
        If _current IsNot _dashboardPage Then Await _current.RefreshAsync()
        If IsDisposed Then Return
        Try
            If Not Await _services.IsAccountUnchangedAsync() Then
                EndSession()
                Return
            End If
            Dim data = Await _services.Dashboard.GetAsync()
            If IsDisposed Then Return
            _lastFailed = False
            _freshAt = data.AsOf
            ShowFreshness()
            _menu.SetShopName(data.ShopName)
            Text = $"BakeSync - {data.ShopName}"
            _productionGroup.SetCount(data.InProgress, "in progress")
            _menuItems(PageName.Productions).SetCount(data.InProgress, "in progress")
            _menuItems(PageName.Orders).SetCount(data.Figures.PendingOrders, "pending")
            _inventoryGroup.SetCount(data.Figures.LowItems + data.LotsToWatch, "to watch")
            _menuItems(PageName.Ingredients).SetCount(data.Figures.LowItems, "low or out of stock")
            _menuItems(PageName.Stock).SetCount(data.LotsToWatch, "lots expired or expiring soon")
            _dashboardPage.ShowData(data)
            TellCompleted(data)
        Catch ex As Exception
            If IsDisposed Then Return
            ' Every 30 seconds the same error would only fill the log
            If Not _lastFailed Then AppLog.WriteError("Refresh the dashboard", ex)
            _lastFailed = True
            ShowFreshness()
            _dashboardPage.ShowRefreshFailed()
        End Try
    End Function

    ''' <summary>An administrator changed this account. An open window is finished first: the next refresh asks again.</summary>
    Private Sub EndSession()
        If IsDisposed OrElse Not Visible OrElse Application.OpenForms.OfType(Of AppDialog)().Any() Then Return
        _timer.Stop()
        Using dialog As New TellDialog("Please sign in again", "An administrator changed your account.", "Sign in again")
            dialog.ShowOver(Me)
        End Using
        If Not IsDisposed AndAlso Visible Then RaiseEvent SignOutRequested()
    End Sub

    Private Sub ShowFreshness()
        If _current Is _dashboardPage AndAlso _lastFailed Then
            ' The dashboard says from when its figures are
            _refresh.SetState("Could not refresh", True)
        ElseIf _lastFailed Then
            _refresh.SetState(If(_freshAt.HasValue, $"Could not refresh. Showing figures from {_freshAt.Value:HH:mm}.", "Could not load."), True)
        ElseIf _current.RefreshFailed Then
            _refresh.SetState("Could not refresh this page.", True)
        Else
            _refresh.SetState(If(_freshAt.HasValue, $"Updated {_freshAt.Value:HH:mm}", ""), False)
        End If
    End Sub

    ''' <summary>A message when somebody else completes a production.</summary>
    Private Sub TellCompleted(data As DashboardData)
        If _seenCompleted IsNot Nothing Then
            For Each item In data.Completed.Where(Function(c) c.UserId <> _user.UserId AndAlso Not _seenCompleted.Contains(c.ProductionId)).Take(3)
                Toast.Show(Me, ToastKind.Success, $"Production {item.ProductionNo} completed")
            Next
        End If
        _seenCompleted = New HashSet(Of Integer)(data.Completed.Select(Function(c) c.ProductionId))
    End Sub

    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing Then
            _timer.Dispose()
            _userMenu.Dispose()
        End If
        MyBase.Dispose(disposing)
    End Sub
End Class
