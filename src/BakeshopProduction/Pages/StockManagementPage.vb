Imports System.Collections.Generic
Imports System.Threading.Tasks

''' <summary>Everything that has stock in one list, with the four things to do with it: in, out, correct the count, history (R14).</summary>
Public Class StockManagementPage
    Inherits ListPage(Of Item)

    Private ReadOnly _items As ItemService
    Private ReadOnly _stock As StockService
    Private ReadOnly _user As UserAccount

    Public Sub New(items As ItemService, stock As StockService, user As UserAccount)
        MyBase.New("Stock management", "Search item", "")
        _items = items
        _stock = stock
        _user = user
        Filters.AddChip("", "All")
        Filters.AddChip("PRODUCTS", "Products")
        Filters.AddChip("INGREDIENTS", "Ingredients")
        Filters.AddChip("LOW", "Low stock")
        Filters.AddChip("OUT", "Out of stock")
        Grid.AddDrawnColumn(NameOf(Item.Item), "Item", 34)
        Grid.AddTextColumn(NameOf(Item.KindText), "Kind", 14)
        Grid.AddTextNumberColumn(NameOf(Item.OnHandText), "On hand", 14)
        Grid.AddTextColumn(NameOf(Item.UnitCode), "Unit", 9)
        Grid.AddDrawnColumn(NameOf(Item.StockStatus), "Status", 19)
        FinishLayout()
    End Sub

    Public Overrides Sub Open(request As PageRequest)
        If request.ItemId <> 0 Then Want(request.ItemId)
        MyBase.Open(request)
    End Sub

    Protected Overrides Function ReadAsync() As Task(Of List(Of Item))
        Return _items.GetAllAsync()
    End Function

    Protected Overrides Function KeyOf(row As Item) As Integer
        Return row.ItemId
    End Function

    Protected Overrides Function LookOf(row As Item) As String
        Return $"{row.Name}|{row.ImageFile}|{row.OnHand}|{row.StockCode}|{row.UnitCode}"
    End Function

    ' What is not in use shows as long as something is left of it, so it can be taken out.
    ' What is out of stock is low too, as on the page Ingredients.
    Protected Overrides Function IsIn(row As Item, filter As String) As Boolean
        Dim isShown = row.IsActive OrElse row.OnHand > 0
        Select Case filter
            Case "PRODUCTS" : Return isShown AndAlso row.IsProduct
            Case "INGREDIENTS" : Return isShown AndAlso Not row.IsProduct
            Case "LOW" : Return row.StockCode = "LOW" OrElse row.StockCode = "OUT"
            Case "OUT" : Return row.StockCode = "OUT"
            Case Else : Return isShown
        End Select
    End Function

    Protected Overrides Function WordsOf(row As Item) As String()
        Return {row.Name, row.Code}
    End Function

    Protected Overrides ReadOnly Property NothingYet As String = "No products or ingredients yet."

    Protected Overrides Sub ShowRow(row As Item)
        Details.ShowHead(row.ImageFile, row.Name, $"{row.Code}, {Display.LowerFirst(row.KindText)}", row.StockStatus)
        Details.ShowFacts("On hand", row.OnHandText, "Set aside", Display.Quantity(row.SetAside, row.DecimalPlaces), "Available", row.AvailableText)
        Details.ShowLines($"Counted in {row.UnitCode}. Low at {row.ReorderText} {row.UnitCode} or less.",
            If(row.Expired > 0, $"{Display.Quantity(row.Expired, row.DecimalPlaces)} {row.UnitCode} is expired and cannot be used.", ""))
        If Not row.IsActive Then
            Details.ShowNote(NoteKind.Info, "**Not in use.** Only what is left of it can be taken out.")
        ElseIf row.OnHand <= 0 Then
            Details.ShowNote(NoteKind.Warning, If(_user.CanEdit, "**Nothing on hand.** Start with Stock in.", "**Nothing on hand.**"))
        End If

        Dim history As New SideAction("History", ButtonKind.Secondary, Sub() RequestOpen(New PageRequest With {.Page = PageName.Movements, .ItemId = row.ItemId, .Label = row.Name}))
        If Not _user.CanEdit Then
            Details.SetActions(history)
            Return
        End If
        Dim hasStock = row.OnHand > 0
        Details.SetActions(
            New SideAction("Stock in", ButtonKind.Primary, Sub() PutIn(row), row.IsActive),
            New SideAction("Stock out", ButtonKind.Danger, Sub() TakeOut(row), hasStock),
            New SideAction("Correct count", ButtonKind.Secondary, Sub() CorrectCount(row), hasStock),
            history)
    End Sub

    Private Sub PutIn(row As Item)
        Dim dialog As New ReceiveStockDialog(_stock, _items, row, True)
        ShowDialogFor(dialog, Function() If(dialog.SavedCount > 1, $"{dialog.SavedCount} items added to stock", $"{dialog.Received} added to stock"))
    End Sub

    Private Sub TakeOut(row As Item)
        Dim dialog As New StockOutDialog(_stock, row)
        ShowDialogFor(dialog, Function() $"{dialog.TakenOut} taken out")
    End Sub

    Private Sub CorrectCount(row As Item)
        Dim dialog As New CorrectCountDialog(_stock, row)
        ShowDialogFor(dialog, Function() dialog.Corrected)
    End Sub
End Class
