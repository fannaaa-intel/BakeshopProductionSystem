Imports System.Collections.Generic
Imports System.Threading.Tasks

''' <summary>All finished products with price and stock (R11).</summary>
Public Class ProductsPage
    Inherits ListPage(Of Item)

    Private ReadOnly _items As ItemService
    Private ReadOnly _user As UserAccount

    Public Sub New(items As ItemService, user As UserAccount)
        MyBase.New("Products", "Search product", If(user.IsAdmin, "Add product", ""))
        _items = items
        _user = user
        Filters.AddChip("", "Active")
        If user.IsAdmin Then Filters.AddChip("NOT_IN_USE", "Not in use")
        Grid.AddDrawnColumn(NameOf(Item.Item), "Product", 32)
        Grid.AddTextColumn(NameOf(Item.Code), "Code", 14)
        Grid.AddTextNumberColumn(NameOf(Item.PriceText), "Price", 17)
        Grid.AddTextNumberColumn(NameOf(Item.AvailableText), "Stock", 15)
        Grid.AddDrawnColumn(NameOf(Item.UseStatus), "Status", 18)
        FinishLayout()
    End Sub

    Protected Overrides Function ReadAsync() As Task(Of List(Of Item))
        Return _items.GetProductsAsync()
    End Function

    Protected Overrides Function KeyOf(row As Item) As Integer
        Return row.ItemId
    End Function

    Protected Overrides Function LookOf(row As Item) As String
        Return $"{row.Name}|{row.Price}|{row.Available}|{row.IsActive}"
    End Function

    Protected Overrides Function IsIn(row As Item, filter As String) As Boolean
        Return row.IsActive = (filter = "")
    End Function

    Protected Overrides Function WordsOf(row As Item) As String()
        Return {row.Name, row.Code}
    End Function

    Protected Overrides ReadOnly Property NothingYet As String = "No products yet."

    Protected Overrides Sub ShowRow(row As Item)
        Details.ShowHead(row.ImageFile, row.Name, row.Code, row.UseStatus)
        Details.ShowFacts("Price", row.PriceText, "Stock", row.AvailableText)
        Details.ShowLines(If(row.ShelfLifeDays.HasValue, $"Stays good for {Days(row.ShelfLifeDays.Value)} after baking.", ""),
            If(row.Expired > 0, $"{Display.Quantity(row.Expired, row.DecimalPlaces)} {row.UnitCode} is expired. Write it off in Stock and expiry.", ""))
        If row.IsActive AndAlso Not row.HasRecipe Then
            Details.ShowNote(NoteKind.Warning, "**No recipe yet.** It cannot be produced until an administrator adds its recipe in the database.")
        ElseIf row.IsActive AndAlso Not row.Price.HasValue Then
            Details.ShowNote(NoteKind.Warning, "**No price yet.** It cannot be ordered until it has a price.")
        End If

        Dim actions As New List(Of SideAction)
        If Not row.IsActive Then
            If _user.IsAdmin Then actions.Add(New SideAction("Use again", ButtonKind.Primary, Sub() RunNow(Function() _items.UseAgainAsync(row.ItemId), $"{row.Name} is in use again", "Use an item again")))
        Else
            If row.HasRecipe Then actions.Add(New SideAction("View recipe", If(_user.IsAdmin, ButtonKind.Secondary, ButtonKind.Primary),
                Sub() RequestOpen(New PageRequest With {.Page = PageName.Bom, .ProductId = row.ItemId})))
            If _user.IsAdmin Then
                actions.Add(New SideAction("Edit", ButtonKind.Primary, Sub() ShowDialogFor(New ItemDialog(_items, row, True), Function() "Product saved")))
                actions.Add(New SideAction("Delete", ButtonKind.Danger, Sub() ItemDialog.AskRemove(_items, row, "Delete", AddressOf ShowDialogFor)))
            End If
        End If
        Details.SetActions(actions.ToArray())
    End Sub

    Private Shared Function Days(count As Integer) As String
        Return If(count = 1, "1 day", $"{count} days")
    End Function

    Protected Overrides Sub OnAdd()
        Dim dialog As New ItemDialog(_items, Nothing, True)
        ShowDialogFor(dialog, Function() If(dialog.SavedCount > 1, $"{dialog.SavedCount} products added", "Product added"))
    End Sub
End Class
