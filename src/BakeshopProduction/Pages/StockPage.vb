Imports System.Collections.Generic
Imports System.Drawing
Imports System.Linq
Imports System.Threading.Tasks
Imports System.Windows.Forms

''' <summary>Every lot with something left, what expires first on top, and writing off spoiled stock.</summary>
Public Class StockPage
    Inherits AppPage

    Private ReadOnly _stock As StockService
    Private ReadOnly _canEdit As Boolean
    Private ReadOnly _filters As New FilterChips With {.Dock = DockStyle.Left, .AccessibleName = "State"}
    Private ReadOnly _search As New AppTextBox With {.Dock = DockStyle.Right, .Width = 230, .Icon = Icons.Search, .Hint = "Search item or lot", .AccessibleName = "Search item or lot", .MaxLength = 60}
    Private ReadOnly _grid As New AppGrid With {.Dock = DockStyle.Fill, .AccessibleName = "Lots"}

    Private ReadOnly _side As New AppPanel With {.Dock = DockStyle.Fill, .AccessibleName = "Details"}
    Private ReadOnly _stack As New StackPanel()
    Private ReadOnly _scroll As New ScrollHolder(_stack)
    Private ReadOnly _photo As New PhotoBox With {.Dock = DockStyle.Left, .Width = 64}
    Private ReadOnly _name As New Label With {.Dock = DockStyle.Top, .Height = 28, .Font = Theme.PanelTitleFont, .UseMnemonic = False, .AutoEllipsis = True, .TextAlign = ContentAlignment.BottomLeft}
    Private ReadOnly _lotNo As New Label With {.Dock = DockStyle.Top, .Height = 22, .Font = Theme.SmallFont, .ForeColor = Theme.Muted}
    Private ReadOnly _pill As New StatusPill With {.Top = 14}
    Private ReadOnly _lotFacts As New FactStrip With {.Height = 48}
    Private ReadOnly _dates As New Label With {.Height = 38, .Font = Theme.SmallFont, .ForeColor = Theme.Muted}
    Private ReadOnly _itemTitle As New Label With {.Height = 24, .Font = Theme.BodyStrongFont, .UseMnemonic = False, .AutoEllipsis = True}
    Private ReadOnly _itemFacts As New FactStrip With {.Height = 48}
    Private ReadOnly _low As New NoteBox With {.Visible = False}
    Private ReadOnly _writeOff As New AppButton With {.Text = "Write off", .Icon = Icons.Delete, .Kind = ButtonKind.Danger, .Dock = DockStyle.Bottom, .Height = 36}

    Private _all As New List(Of StockLot)
    Private _wantedLot As Integer
    Private _wantedItem As Integer
    Private _wantedName As String = ""
    Private _isResetting As Boolean

    Public Sub New(stock As StockService, canEdit As Boolean)
        _stock = stock
        _canEdit = canEdit
        Title = "Stock and expiry"
        SuspendLayout()
        Padding = New Padding(24, 20, 24, 20)

        _filters.AddChip("", "All")
        _filters.AddChip("EXPIRING_SOON", "Expiring soon")
        _filters.AddChip("EXPIRED", "Expired")
        Dim top As New Panel With {.Dock = DockStyle.Top, .Height = 52, .Padding = New Padding(0, 0, 0, 16)}
        top.Controls.Add(_filters)
        top.Controls.Add(_search)

        _grid.AddDrawnColumn(NameOf(StockLot.Item), "Item", 26)
        _grid.AddTextColumn(NameOf(StockLot.LotNo), "Lot", 17).MinimumWidth = Theme.Px(104)
        _grid.AddTextNumberColumn(NameOf(StockLot.OnHandText), "On hand", 17)
        _grid.AddTextColumn(NameOf(StockLot.ExpiryText), "Expires", 18).MinimumWidth = Theme.Px(100)
        _grid.AddDrawnColumn(NameOf(StockLot.State), "Days left", 19).MinimumWidth = Theme.Px(118)
        _grid.SortBy(NameOf(StockLot.State), NameOf(StockLot.DaysLeft))

        Dim head As New Panel With {.Height = 64}
        Dim words As New Panel With {.Dock = DockStyle.Fill, .Padding = New Padding(14, 4, 0, 0)}
        words.Controls.Add(_lotNo)
        words.Controls.Add(_name)
        head.Controls.Add(words)
        head.Controls.Add(_photo)
        Dim state As New Panel With {.Height = 50}
        state.Controls.Add(_pill)
        _stack.AddPart(head, 0)
        _stack.AddPart(state, 0)
        _stack.AddPart(_lotFacts, 8)
        _stack.AddPart(_dates, 20)
        _stack.AddPart(_itemTitle, 4)
        _stack.AddPart(_itemFacts, 16)
        _stack.AddPart(_low, 0)
        _side.Controls.Add(_scroll)
        _side.Controls.Add(_writeOff)
        Dim holder As New Panel With {.Dock = DockStyle.Right, .Width = 336, .Padding = New Padding(16, 0, 0, 0)}
        holder.Controls.Add(_side)
        Controls.Add(_grid)
        Controls.Add(holder)
        Controls.Add(top)
        ResumeLayout(True)

        ShowLot(Nothing)
        _grid.Loading = True
        AddHandler _filters.ChosenChanged, AddressOf OnFilter
        AddHandler _search.TextChanged, AddressOf OnFilter
        AddHandler _grid.CurrentCellChanged, Sub() If Not _grid.IsFilling Then ShowLot(Selected)
        AddHandler _grid.EmptyActionClick, AddressOf OnEmptyAction
        AddHandler _writeOff.Click, AddressOf OnWriteOff
    End Sub

    Private ReadOnly Property Selected As StockLot
        Get
            Return TryCast(_grid.CurrentRow?.DataBoundItem, StockLot)
        End Get
    End Property

    Public Overrides Sub Open(request As PageRequest)
        If request.LotId <> 0 OrElse request.ItemId <> 0 Then
            _wantedLot = request.LotId
            _wantedItem = request.ItemId
            _wantedName = request.Label
            ResetSearch("")
        End If
        _grid.Focus()
    End Sub

    Public Overrides Function FocusSearch() As Boolean
        _search.FocusText()
        Return True
    End Function

    Private Sub ResetSearch(words As String)
        _isResetting = True
        _search.Text = words
        _filters.Choose("")
        _isResetting = False
        _grid.ForgetRows()
    End Sub

    Private Sub OnFilter(sender As Object, e As EventArgs)
        If _isResetting OrElse Not HasData Then Return
        _grid.ForgetRows()
        ShowLots(0)
    End Sub

    Protected Overrides Async Function LoadAsync() As Task
        _all = Await _stock.GetLotsAsync()
        If IsDisposed Then Return
        _grid.Loading = False
        Dim wanted = If(_wantedLot <> 0, _all.FirstOrDefault(Function(l) l.LotId = _wantedLot), _all.FirstOrDefault(Function(l) l.ItemId = _wantedItem))
        If (_wantedLot <> 0 OrElse _wantedItem <> 0) AndAlso wanted Is Nothing Then
            Toast.Show(Me, ToastKind.Info, If(_wantedName = "", "Nothing is left of this lot.", $"Nothing is left of {_wantedName}."))
        End If
        _wantedLot = 0
        _wantedItem = 0
        ShowLots(If(wanted Is Nothing, 0, wanted.LotId))
    End Function

    ' All lots are in memory already, so filter and search answer at once
    Private Sub ShowLots(selectLot As Integer)
        Dim words = _search.Text.Trim()
        Dim found = _all.Where(Function(l) l.ItemName.IndexOf(words, StringComparison.CurrentCultureIgnoreCase) >= 0 OrElse
                                           l.LotNo.IndexOf(words, StringComparison.OrdinalIgnoreCase) >= 0).ToList()
        _filters.SetCount("", found.Count)
        For Each code In {"EXPIRING_SOON", "EXPIRED"}
            _filters.SetCount(code, found.Where(Function(l) l.StateCode = code).Count())
        Next
        Dim lots = found.Where(Function(l) _filters.Chosen = "" OrElse l.StateCode = _filters.Chosen).ToList()
        If _all.Count = 0 Then
            _grid.SetEmptyMessage("No stock yet. Lots appear when stock comes in or a production is completed.")
        ElseIf words = "" Then
            _grid.SetEmptyMessage(If(_filters.Chosen = "EXPIRED", "Nothing is expired.", "Nothing expires soon."), "Show all")
        Else
            _grid.SetEmptyMessage("Nothing matches your search.", "Clear search")
        End If
        _grid.SetRows(lots, Function(l) l.LotId, Function(l) $"{l.OnHand}|{l.StateCode}|{l.DaysLeft}", selectLot)
        ShowLot(Selected)
    End Sub

    Protected Overrides Sub ShowLoadFailed(message As String)
        _grid.Loading = False
        _grid.SetEmptyMessage(message, "Try again")
    End Sub

    Private Async Sub OnEmptyAction(sender As Object, e As EventArgs)
        If Not HasData Then
            Await RefreshAsync()
        Else
            ResetSearch("")
            ShowLots(0)
        End If
    End Sub

    Private Sub ShowLot(lot As StockLot)
        _stack.Visible = lot IsNot Nothing
        _low.SetNote(NoteKind.Warning, If(lot IsNot Nothing AndAlso lot.IsLow, $"**{lot.ItemName} is low.** Order more soon.", ""))
        _writeOff.Visible = lot IsNot Nothing AndAlso _canEdit
        If lot Is Nothing Then Return
        If _lotNo.Text <> lot.LotNo Then _scroll.GoToTop()
        _photo.SetPhoto(lot.ImageFile, lot.ItemName)
        _name.Text = lot.ItemName
        _lotNo.Text = lot.LotNo
        _pill.Visible = lot.State.Name <> ""
        _pill.SetStatus(If(lot.StateCode = "OK", "COMPLETED", lot.StateCode), lot.State.Name)
        _lotFacts.SetFacts("Left in this lot", lot.OnHandText)
        _dates.Text = $"Came in {lot.ReceivedText}{Environment.NewLine}{If(lot.ExpiryDate.HasValue, If(lot.StateCode = "EXPIRED", "Expired after ", "Good until ") & lot.ExpiryText, lot.ExpiryText)}"
        _itemTitle.Text = $"All lots of {lot.ItemName}, in {lot.UnitCode}"
        _itemFacts.SetFacts("On hand", Display.Quantity(lot.ItemOnHand, lot.DecimalPlaces), "Set aside", Display.Quantity(lot.ItemSetAside, lot.DecimalPlaces),
            "Available", Display.Quantity(lot.ItemAvailable, lot.DecimalPlaces))
    End Sub

    Private Sub OnWriteOff(sender As Object, e As EventArgs)
        Dim lot = Selected
        If lot Is Nothing Then Return
        Using dialog As New WriteOffDialog(_stock, lot)
            If dialog.ShowOver(FindForm()) = DialogResult.OK Then Toast.Show(Me, ToastKind.Success, $"{dialog.WrittenOff} written off")
        End Using
        TellDataChanged()
    End Sub
End Class
