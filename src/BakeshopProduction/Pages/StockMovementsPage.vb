Imports System.Drawing
Imports System.Threading.Tasks
Imports System.Windows.Forms

''' <summary>Everything that went in and out of stock, newest first (R7). Viewing only.</summary>
Public Class StockMovementsPage
    Inherits AppPage

    Private ReadOnly _stock As StockService
    Private ReadOnly _filters As New FilterChips With {.Dock = DockStyle.Left, .AccessibleName = "Kind of movement"}
    Private ReadOnly _days As New FilterChips With {.Dock = DockStyle.Right, .AccessibleName = "Days"}
    Private ReadOnly _search As New AppTextBox With {.Dock = DockStyle.Right, .Width = 230, .Icon = Icons.Search, .Hint = "Item, lot or production", .AccessibleName = "Search item, lot or production", .MaxLength = 60}
    Private ReadOnly _grid As New AppGrid With {.Dock = DockStyle.Fill, .AccessibleName = "Stock movements"}
    Private ReadOnly _top As New Panel With {.Dock = DockStyle.Top, .Height = 52, .Padding = New Padding(0, 0, 0, 16)}
    Private ReadOnly _second As New Panel With {.Dock = DockStyle.Top, .Height = 52, .Padding = New Padding(0, 0, 0, 16), .Visible = False}
    Private ReadOnly _gap As New Panel With {.Dock = DockStyle.Right, .Width = 8}
    Private ReadOnly _count As New Label With {.Dock = DockStyle.Bottom, .Height = 28, .TextAlign = ContentAlignment.BottomLeft, .Font = Theme.SmallFont, .ForeColor = Theme.Muted}
    Private ReadOnly _typing As New Timer With {.Interval = 250}
    Private _isResetting As Boolean
    ' The history of one item: only while its name is still in the search
    Private _itemId As Integer
    Private _itemName As String = ""

    Public Sub New(stock As StockService)
        _stock = stock
        Title = "Stock movements"
        SuspendLayout()
        Padding = New Padding(24, 20, 24, 14)

        _filters.AddChip("", "All")
        _filters.AddChip("USED", "Used in production")
        _filters.AddChip("MADE", "Finished goods in")
        _filters.AddChip("RECEIVED", "Received")
        _filters.AddChip("TAKEN", "Taken out")
        _days.AddChip("", "Any day")
        _days.AddChip("7", "7 days")
        _days.AddChip("1", "Today")
        _top.Controls.Add(_filters)
        _top.Controls.Add(_days)
        _top.Controls.Add(_gap)
        _top.Controls.Add(_search)

        _grid.AddTextColumn(NameOf(StockMovement.MovedAtText), "Date and time", 15.5F)
        _grid.AddDrawnColumn(NameOf(StockMovement.Item), "Item", 16.5F)
        _grid.AddTextColumn(NameOf(StockMovement.TypeName), "Movement", 16)
        _grid.AddDrawnColumn(NameOf(StockMovement.Quantity), "Quantity", 12, True)
        _grid.AddTextColumn(NameOf(StockMovement.LotNo), "Lot", 11)
        _grid.AddTextColumn(NameOf(StockMovement.ExpiryText), "Expires", 11.5F)
        _grid.AddTextColumn(NameOf(StockMovement.Reason), "Production or reason", 16)
        _grid.AddTextColumn(NameOf(StockMovement.MovedBy), "Recorded by", 17)
        _grid.HideWhenNarrow(NameOf(StockMovement.ExpiryText), 1050)
        ' Always newest first: the table shows only the newest ones
        _grid.CanSort = False
        Controls.Add(_grid)
        Controls.Add(_count)
        Controls.Add(_second)
        Controls.Add(_top)
        ResumeLayout(True)

        _grid.Loading = True
        AddHandler _filters.ChosenChanged, Async Sub() Await NewListAsync()
        AddHandler _days.ChosenChanged, Async Sub() Await NewListAsync()
        AddHandler _search.TextChanged,
            Sub()
                _typing.Stop()
                If Not _isResetting Then _typing.Start()
            End Sub
        AddHandler _typing.Tick,
            Async Sub()
                _typing.Stop()
                Await NewListAsync()
            End Sub
        AddHandler _grid.EmptyActionClick, AddressOf OnEmptyAction
    End Sub

    Public Overrides Sub Open(request As PageRequest)
        If request.ItemId <> 0 Then
            _itemId = request.ItemId
            _itemName = request.Label
            _isResetting = True
            _search.Text = request.Label
            _filters.Choose("")
            _days.Choose("")
            _isResetting = False
            ' The old rows belong to another search. The main window reads the page again after this.
            HasData = False
            _grid.ForgetRows()
        End If
        FitSearch()
        _grid.Focus()
    End Sub

    Protected Overrides Sub OnSizeChanged(e As EventArgs)
        MyBase.OnSizeChanged(e)
        FitSearch()
    End Sub

    Private Sub FitSearch()
        If _search Is Nothing Then Return
        ' In a small window the days and the search get their own row, so they never lie over the filters
        Dim isSmall = Width < Theme.Px(1005)
        Dim row = If(isSmall, _second, _top)
        If _search.Parent IsNot row Then
            For Each part In New Control() {_days, _gap, _search}
                row.Controls.Add(part)
            Next
            _second.Visible = isSmall
        End If
        _search.Width = Theme.Px(If(Not isSmall AndAlso Width < Theme.Px(1060), 150, 230))
    End Sub

    Public Overrides Function FocusSearch() As Boolean
        _search.FocusText()
        Return True
    End Function

    Private Async Function NewListAsync() As Task
        If _isResetting Then Return
        ' The old rows do not belong to the new filter, so they must not stay if reading fails
        HasData = False
        _grid.ForgetRows()
        Await RefreshAsync()
    End Function

    Protected Overrides Async Function LoadAsync() As Task
        Dim filter = _filters.Chosen, words = _search.Text.Trim()
        Dim firstDay As Date? = Nothing
        If _days.Chosen <> "" Then firstDay = Date.Today.AddDays(1 - Integer.Parse(_days.Chosen, Globalization.CultureInfo.InvariantCulture))
        Dim oneItem = _itemId <> 0 AndAlso words = _itemName
        Dim list = Await _stock.GetMovementsAsync(filter, If(oneItem, _itemId, 0), If(oneItem, "", words), firstDay)
        If IsDisposed Then Return
        _grid.Loading = False
        If filter = "" AndAlso words = "" AndAlso Not firstDay.HasValue Then
            _grid.SetEmptyMessage("No stock movements yet. They appear when stock comes in or a production is completed.")
        ElseIf oneItem AndAlso filter = "" AndAlso Not firstDay.HasValue Then
            _grid.SetEmptyMessage($"No stock movements of {_itemName} yet.", "Show all items")
        Else
            _grid.SetEmptyMessage("Nothing matches your search.", "Clear search")
        End If
        _grid.SetRows(list.Rows, Function(m) m.MovementId, Function(m) "")
        _count.Text = If(list.Total = 0, "", $"Newest first, showing {Display.Quantity(list.Rows.Count, 0)} of {Display.Quantity(list.Total, 0)}")
    End Function

    Protected Overrides Sub ShowLoadFailed(message As String)
        _grid.Loading = False
        _grid.SetRows(New List(Of StockMovement), Function(x) x.MovementId, Function(x) "")
        _count.Text = ""
        _grid.SetEmptyMessage(message, "Try again")
    End Sub

    Private Async Sub OnEmptyAction(sender As Object, e As EventArgs)
        If Not HasData Then
            Await RefreshAsync()
            Return
        End If
        _isResetting = True
        _search.Text = ""
        _filters.Choose("")
        _days.Choose("")
        _isResetting = False
        Await NewListAsync()
    End Sub

    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing Then _typing.Dispose()
        MyBase.Dispose(disposing)
    End Sub
End Class
