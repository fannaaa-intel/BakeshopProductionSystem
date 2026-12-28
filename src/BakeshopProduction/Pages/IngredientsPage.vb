Imports System.Collections.Generic
Imports System.Threading.Tasks

''' <summary>All raw materials with their stock: what is good, low or out (R10).</summary>
Public Class IngredientsPage
    Inherits ListPage(Of Item)

    Private ReadOnly _items As ItemService
    Private ReadOnly _stock As StockService
    Private ReadOnly _user As UserAccount

    Public Sub New(items As ItemService, stock As StockService, user As UserAccount)
        MyBase.New("Ingredients", "Search ingredient", If(user.IsAdmin, "Add ingredient", ""))
        _items = items
        _stock = stock
        _user = user
        Filters.AddChip("", "All ingredients")
        Filters.AddChip("LOW", "Low stock")
        Filters.AddChip("OUT", "Out of stock")
        If user.IsAdmin Then Filters.AddChip("NOT_IN_USE", "Not in use")
        Grid.AddTextColumn(NameOf(Item.Code), "Code", 13)
        Grid.AddTextColumn(NameOf(Item.Name), "Ingredient", 30)
        Grid.AddTextNumberColumn(NameOf(Item.AvailableText), "Available", 17)
        Grid.AddTextColumn(NameOf(Item.UnitCode), "Unit", 10)
        Grid.AddTextNumberColumn(NameOf(Item.ReorderText), "Low at", 15)
        Grid.AddDrawnColumn(NameOf(Item.StockStatus), "Status", 19)
        FinishLayout()
    End Sub

    Public Overrides Sub Open(request As PageRequest)
        If request.ItemId <> 0 Then Want(request.ItemId)
        MyBase.Open(request)
    End Sub

    Protected Overrides Function ReadAsync() As Task(Of List(Of Item))
        Return _items.GetIngredientsAsync()
    End Function

    Protected Overrides Function KeyOf(row As Item) As Integer
        Return row.ItemId
    End Function

    Protected Overrides Function LookOf(row As Item) As String
        Return $"{row.Name}|{row.Available}|{row.ReorderLevel}|{row.StockCode}|{row.UnitCode}"
    End Function

    ' What is out of stock is low too, so the number here is the number on the dashboard
    Protected Overrides Function IsIn(row As Item, filter As String) As Boolean
        Select Case filter
            Case "" : Return row.IsActive
            Case "LOW" : Return row.StockCode = "LOW" OrElse row.StockCode = "OUT"
            Case Else : Return row.StockCode = filter
        End Select
    End Function

    Protected Overrides Function WordsOf(row As Item) As String()
        Return {row.Name, row.Code}
    End Function

    Protected Overrides ReadOnly Property NothingYet As String = "No ingredients yet."

    Protected Overrides Sub ShowRow(row As Item)
        Details.ShowHead(row.ImageFile, row.Name, row.Code, row.StockStatus)
        Details.ShowFacts("On hand", row.OnHandText, "Set aside", Display.Quantity(row.SetAside, row.DecimalPlaces), "Available", row.AvailableText)
        Details.ShowLines($"Counted in {row.UnitCode}. Low at {row.ReorderText} {row.UnitCode} or less.",
            If(row.Expired > 0, $"{Display.Quantity(row.Expired, row.DecimalPlaces)} {row.UnitCode} is expired. Write it off in Stock and expiry.", ""))
        If row.StockCode = "LOW" OrElse row.StockCode = "OUT" Then Details.ShowNote(NoteKind.Warning, $"**{row.Name} is {If(row.StockCode = "LOW", "low", "out of stock")}.** Order more soon.")

        Dim actions As New List(Of SideAction)
        If Not row.IsActive Then
            If _user.IsAdmin Then actions.Add(New SideAction("Use again", ButtonKind.Primary, Sub() RunNow(Function() _items.UseAgainAsync(row.ItemId), $"{row.Name} is in use again", "Use an item again")))
        Else
            If _user.CanEdit Then actions.Add(New SideAction("Receive stock", ButtonKind.Primary, Sub() ReceiveStock(row)))
            If _user.IsAdmin Then
                actions.Add(New SideAction("Edit", ButtonKind.Secondary, Sub() ShowDialogFor(New ItemDialog(_items, row, False), Function() "Ingredient saved")))
                actions.Add(New SideAction("Remove", ButtonKind.Danger, Sub() ItemDialog.AskRemove(_items, row, "Remove", AddressOf ShowDialogFor)))
            End If
        End If
        Details.SetActions(actions.ToArray())
    End Sub

    Protected Overrides Sub OnAdd()
        Dim dialog As New ItemDialog(_items, Nothing, False)
        ShowDialogFor(dialog, Function() If(dialog.SavedCount > 1, $"{dialog.SavedCount} ingredients added", "Ingredient added"))
    End Sub

    Private Sub ReceiveStock(row As Item)
        Dim dialog As New ReceiveStockDialog(_stock, _items, row, False)
        ShowDialogFor(dialog, Function() If(dialog.SavedCount > 1, $"{dialog.SavedCount} deliveries received", $"{dialog.Received} received"))
    End Sub
End Class
