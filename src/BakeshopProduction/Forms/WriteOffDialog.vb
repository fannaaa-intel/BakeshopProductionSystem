Imports System.Threading.Tasks
Imports System.Windows.Forms

''' <summary>Takes expired or spoiled stock out of one lot. The reason is required.</summary>
Public Class WriteOffDialog
    Inherits ActionDialog

    Private ReadOnly _stock As StockService
    Private ReadOnly _lot As StockLot
    Private ReadOnly _quantity As New AppTextBox With {.AccessibleName = "Quantity", .Height = Theme.ControlHeight, .MaxLength = 14}
    Private ReadOnly _reason As New AppTextBox With {.AccessibleName = "Reason", .Height = Theme.ControlHeight, .MaxLength = 255, .Hint = "For example: expired, moldy, wet"}

    Public Sub New(stock As StockService, lot As StockLot)
        MyBase.New("Write off", "Write off", ButtonKind.Danger, 460)
        _stock = stock
        _lot = lot
        _quantity.Text = Display.Plain(lot.OnHand)
        SetFooterNote("This cannot be undone.")
        AddRow(New Label With {.AutoSize = True, .ForeColor = Theme.Muted, .UseMnemonic = False,
            .Text = $"{lot.ItemName}, {lot.LotNo}. {lot.OnHandText} left" & If(lot.DaysLeft.HasValue, $", {Display.LowerFirst(Display.DaysLeft(lot.DaysLeft.Value))}.", ".")}, 16)
        AddRow(New Label With {.AutoSize = True, .Font = Theme.SmallStrongFont, .Text = $"Quantity, in {lot.UnitCode}"}, 6)
        AddRow(_quantity, 14)
        AddRow(New Label With {.AutoSize = True, .Font = Theme.SmallStrongFont, .Text = "Reason"}, 6)
        AddRow(_reason, 12)
    End Sub

    ''' <summary>What was written off, for the message.</summary>
    Public ReadOnly Property WrittenOff As String = ""

    Protected Overrides ReadOnly Property WorkName As String = "Write off stock"

    Protected Overrides Sub OnShown(e As EventArgs)
        MyBase.OnShown(e)
        _reason.FocusText()
    End Sub

    Protected Overrides Async Function WorkAsync() As Task
        Dim quantity = Display.ReadNumber(_quantity.Text)
        If Not quantity.HasValue Then Throw New BusinessException("Type the quantity as a number.", Nothing)
        Await _stock.WriteOffAsync(_lot.LotId, quantity.Value, _reason.Text)
        _WrittenOff = $"{Display.Quantity(quantity.Value, _lot.DecimalPlaces)} {_lot.UnitCode} of {_lot.ItemName}"
    End Function
End Class
