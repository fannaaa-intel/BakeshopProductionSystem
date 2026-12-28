Imports System.Threading.Tasks

''' <summary>Takes spoiled, damaged or lost stock of one item out. The reason is required.</summary>
Public Class StockOutDialog
    Inherits ActionDialog

    Private ReadOnly _stock As StockService
    Private ReadOnly _item As Item
    Private ReadOnly _quantity As New AppTextBox With {.MaxLength = 12}
    Private ReadOnly _reason As New AppTextBox With {.MaxLength = 255, .Hint = "For example: spoiled, damaged, given away"}

    Public Sub New(stock As StockService, item As Item)
        MyBase.New("Stock out", "Take out of stock", ButtonKind.Danger, 460)
        _stock = stock
        _item = item
        SetFooterNote("This cannot be undone.")
        AddWords($"{item.Name}. {item.OnHandText} {item.UnitCode} on hand" &
            If(item.Expired > 0, $", {Display.Quantity(item.Expired, item.DecimalPlaces)} of it expired.", ".") &
            Environment.NewLine & "What expires first goes out first.")
        AddField($"Quantity, in {item.UnitCode}", _quantity)
        AddField("Reason", _reason, 12)
    End Sub

    ''' <summary>What was taken out, for the message.</summary>
    Public ReadOnly Property TakenOut As String = ""

    Protected Overrides ReadOnly Property WorkName As String = "Take stock out"

    Protected Overrides Sub OnShown(e As EventArgs)
        MyBase.OnShown(e)
        _quantity.FocusText()
    End Sub

    Protected Overrides Async Function WorkAsync() As Task
        Dim quantity = Display.ReadNumber(_quantity.Text)
        If Not quantity.HasValue Then Throw New BusinessException("Type the quantity as a number.", Nothing)
        Await _stock.TakeOutAsync(_item.ItemId, quantity.Value, _reason.Text)
        _TakenOut = $"{Display.Quantity(quantity.Value, _item.DecimalPlaces)} {_item.UnitCode} of {_item.Name}"
    End Function
End Class
