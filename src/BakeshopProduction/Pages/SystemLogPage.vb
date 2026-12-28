Imports System.Collections.Generic
Imports System.Drawing
Imports System.Threading.Tasks
Imports System.Windows.Forms

''' <summary>Who did what, and when: sign-ins, productions, orders, stock and settings (R13). For administrators only.</summary>
Public Class SystemLogPage
    Inherits AppPage

    Private ReadOnly _settings As SettingsService
    Private ReadOnly _filters As New FilterChips With {.Dock = DockStyle.Left, .AccessibleName = "Kind"}
    Private ReadOnly _search As New AppTextBox With {.Dock = DockStyle.Right, .Width = 200, .Icon = Icons.Search, .Hint = "Search", .AccessibleName = "Search the log", .MaxLength = 60}
    Private ReadOnly _first As New AppDateBox With {.Dock = DockStyle.Left, .Width = 176, .AccessibleName = "From"}
    Private ReadOnly _last As New AppDateBox With {.Dock = DockStyle.Left, .Width = 176, .AccessibleName = "To"}
    Private ReadOnly _grid As New AppGrid With {.Dock = DockStyle.Fill, .AccessibleName = "System log"}
    Private ReadOnly _count As New Label With {.Dock = DockStyle.Bottom, .Height = 28, .TextAlign = ContentAlignment.BottomLeft, .Font = Theme.SmallFont, .ForeColor = Theme.Muted}
    Private ReadOnly _typing As New Timer With {.Interval = 250}
    Private ReadOnly _numbers As New Dictionary(Of String, Integer)
    Private _isResetting As Boolean

    Public Sub New(settings As SettingsService)
        _settings = settings
        Title = "System logs"
        SuspendLayout()
        Padding = New Padding(24, 20, 24, 14)
        _filters.AddChip("", "All")
        _filters.AddChip("SIGN_IN", "Sign-ins")
        _filters.AddChip("PRODUCTION", "Productions")
        _filters.AddChip("ORDER", "Orders")
        _filters.AddChip("STOCK", "Stock")
        _filters.AddChip("SETTINGS", "Settings")
        _first.MakeOptional("From any day")
        _last.MakeOptional("To any day")
        Dim top As New Panel With {.Dock = DockStyle.Top, .Height = 52, .Padding = New Padding(0, 0, 0, 16)}
        top.Controls.Add(_filters)
        top.Controls.Add(_search)
        KeepRoomFor(top, _search)
        Dim days As New Panel With {.Dock = DockStyle.Top, .Height = 52, .Padding = New Padding(0, 0, 0, 16)}
        days.Controls.Add(_last)
        days.Controls.Add(New Panel With {.Dock = DockStyle.Left, .Width = 8})
        days.Controls.Add(_first)
        _grid.AddTextColumn(NameOf(LogRow.HappenedAtText), "Date and time", 16)
        _grid.AddTextColumn(NameOf(LogRow.Person), "Who", 18)
        _grid.AddTextColumn(NameOf(LogRow.Action), "What", 21)
        _grid.AddTextColumn(NameOf(LogRow.Detail), "Details", 45)
        _grid.HideSelection()
        ' Always newest first: the table shows only the newest ones
        _grid.CanSort = False
        Controls.Add(_grid)
        Controls.Add(_count)
        Controls.Add(days)
        Controls.Add(top)
        ResumeLayout(True)

        _grid.Loading = True
        AddHandler _filters.ChosenChanged, Async Sub() Await NewListAsync()
        AddHandler _first.DayChanged, Async Sub() Await NewListAsync()
        AddHandler _last.DayChanged, Async Sub() Await NewListAsync()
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
        Dim list = Await _settings.GetLogAsync(_filters.Chosen, _search.Text.Trim(), _first.Day, _last.Day)
        If IsDisposed Then Return
        _grid.Loading = False
        _grid.SetEmptyMessage("Nothing matches your search.", "Clear search")
        _grid.SetRows(list.Rows, AddressOf NumberOf, Function(r) "")
        _count.Text = If(list.Total = 0, "", $"Newest first, showing {Display.Quantity(list.Rows.Count, 0)} of {Display.Quantity(list.Total, 0)}")
    End Function

    ' The table wants a number for each row, and a log line has a text
    Private Function NumberOf(row As LogRow) As Integer
        Dim number = 0
        If Not _numbers.TryGetValue(row.Key, number) Then
            number = _numbers.Count + 1
            _numbers.Add(row.Key, number)
        End If
        Return number
    End Function

    Protected Overrides Sub ShowLoadFailed(message As String)
        _grid.Loading = False
        _grid.ForgetRows()
        _grid.SetRows(New List(Of LogRow), Function(r) 0, Function(r) "")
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
        _first.Day = Nothing
        _last.Day = Nothing
        _isResetting = False
        Await NewListAsync()
    End Sub

    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing Then _typing.Dispose()
        MyBase.Dispose(disposing)
    End Sub
End Class
