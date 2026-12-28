Imports System.Linq
Imports System.Threading.Tasks

''' <summary>Adds or edits an ingredient or a finished product. The database makes the code.</summary>
Public Class ItemDialog
    Inherits ActionDialog

    Private ReadOnly _items As ItemService
    Private ReadOnly _item As Item
    Private ReadOnly _isProduct As Boolean
    Private ReadOnly _name As New AppTextBox With {.MaxLength = 100}
    Private ReadOnly _unit As New AppComboBox()
    Private ReadOnly _price As New AppTextBox With {.MaxLength = 12, .Hint = "0.00"}
    Private ReadOnly _shelfLife As New AppTextBox With {.MaxLength = 4}
    Private ReadOnly _reorder As New AppTextBox With {.MaxLength = 12}

    ''' <summary>Without an item, it adds a new one.</summary>
    Public Sub New(items As ItemService, item As Item, isProduct As Boolean)
        MyBase.New($"{If(item Is Nothing, "Add", "Edit")} {If(isProduct, "product", "ingredient")}", "Save", ButtonKind.Primary, 640)
        _items = items
        _item = item
        _isProduct = isProduct
        AddField("Name", _name)
        If isProduct Then
            AddPair("Price in pesos", _price, "Days it stays good after baking", _shelfLife)
        End If
        AddPair("Unit", _unit, "Low stock at this amount or less", _reorder)
        _reorder.Text = "0"
        If item Is Nothing Then
            AllowAnother("Save and add another")
            Return
        End If
        _name.Text = item.Name
        _reorder.Text = Display.Plain(item.ReorderLevel)
        If item.Price.HasValue Then _price.Text = Display.Plain(item.Price.Value)
        If item.ShelfLifeDays.HasValue Then _shelfLife.Text = Display.Plain(item.ShelfLifeDays.Value)
    End Sub

    Protected Overrides ReadOnly Property WorkName As String = "Save an item"

    Protected Overrides Async Sub OnShown(e As EventArgs)
        MyBase.OnShown(e)
        _name.FocusText()
        Try
            Dim units = Await _items.GetUnitsAsync()
            If IsDisposed Then Return
            ' Finished products are counted in pieces most of the time
            Dim usual = If(_item IsNot Nothing, units.FirstOrDefault(Function(u) u.Id = _item.UnitId),
                units.FirstOrDefault(Function(u) u.Name.EndsWith(If(_isProduct, "(pc)", "(kg)"), StringComparison.Ordinal)))
            _unit.SetChoices(units, If(usual, units.FirstOrDefault()))
        Catch ex As Exception
            Dim message = AppErrors.LoadMessageFor(ex, "Read the units")
            If Not IsDisposed Then ShowProblem(message)
        End Try
    End Sub

    Protected Overrides Function WorkAsync() As Task
        Dim input As New ItemInput With {.IsProduct = _isProduct, .Name = _name.Text}
        If _item IsNot Nothing Then input.ItemId = _item.ItemId
        Dim unit = TryCast(_unit.Chosen, Choice)
        If unit Is Nothing Then Throw New BusinessException("Choose a unit.", Nothing)
        input.UnitId = unit.Id
        input.ReorderLevel = NumberIn(_reorder, "Type the low stock amount as a number.")
        If _isProduct Then
            input.Price = NumberIn(_price, "Type the price as a number.")
            Dim days = NumberIn(_shelfLife, "Type the days as a number.")
            If days <> Math.Floor(days) OrElse days > 9999 Then Throw New BusinessException("Type the days as a whole number.", Nothing)
            input.ShelfLifeDays = CInt(days)
            If input.Price.Value <> Math.Round(input.Price.Value, 2) Then Throw New BusinessException("A price has at most 2 decimals.", Nothing)
        End If
        Return _items.SaveAsync(input)
    End Function

    ' The unit and the days are often the same for the next one
    Protected Overrides Function StartAgain() As String
        Dim saved = _name.Text.Trim() & " saved."
        _name.Text = ""
        _price.Text = ""
        _reorder.Text = "0"
        _name.FocusText()
        Return saved
    End Function

    Private Shared Function NumberIn(box As AppTextBox, problem As String) As Decimal
        Dim value = Display.ReadNumber(box.Text)
        If Not value.HasValue Then Throw New BusinessException(problem, Nothing)
        Return value.Value
    End Function

    ''' <summary>Asks before an item is removed. show is how the page opens a window.</summary>
    Public Shared Sub AskRemove(items As ItemService, item As Item, actionText As String, show As Func(Of ActionDialog, Func(Of String), Boolean))
        Dim wasDeleted = False
        show(New AskDialog($"{actionText} {item.Name}",
            "It disappears from the lists. If it was used before, the old records stay and you can put it back in use later.",
            actionText, ButtonKind.Danger, "Remove an item",
            Async Function(reason)
                wasDeleted = Await items.RemoveAsync(item.ItemId)
            End Function),
            Function() $"{item.Name} {If(wasDeleted, "deleted", "taken out of use")}")
    End Sub
End Class
