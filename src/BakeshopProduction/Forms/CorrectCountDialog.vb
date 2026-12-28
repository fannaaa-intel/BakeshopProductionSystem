Imports System.Threading.Tasks
Imports System.Windows.Forms

''' <summary>The shelf and the system do not agree: the user types what was really counted. The reason is required.</summary>
Public Class CorrectCountDialog
    Inherits ActionDialog

    Private ReadOnly _stock As StockService
    Private ReadOnly _item As Item
    Private ReadOnly _counted As New AppTextBox With {.MaxLength = 12}
    Private ReadOnly _difference As New Label With {.AutoSize = True, .ForeColor = Theme.Muted, .UseMnemonic = False}
    Private ReadOnly _reason As New AppTextBox With {.MaxLength = 255, .Hint = "For example: weekly count"}

    Public Sub New(stock As StockService, item As Item)
        MyBase.New("Correct count", "Save the count", ButtonKind.Primary, 460)
        _stock = stock
        _item = item
        AddWords($"{item.Name}. The system says {item.OnHandText} {item.UnitCode} on hand." & Environment.NewLine &
            If(item.Expired > 0, $"Count everything, also the {Display.Quantity(item.Expired, item.DecimalPlaces)} {item.UnitCode} that is expired.", "Count everything on the shelf."))
        AddField($"Counted now, in {item.UnitCode}", _counted, 6)
        AddRow(_difference, 14)
        AddField("Reason", _reason, 12)
        AddHandler _counted.TextChanged, Sub() ShowDifference()
        ShowDifference()
    End Sub

    ''' <summary>The new stock, for the message.</summary>
    Public ReadOnly Property Corrected As String = ""

    Protected Overrides ReadOnly Property WorkName As String = "Correct the count"

    Private Sub ShowDifference()
        Dim counted = Display.ReadNumber(_counted.Text)
        If Not counted.HasValue Then
            _difference.Text = "The difference shows here."
            Return
        End If
        Dim change = counted.Value - _item.OnHand
        Dim size = $"{Display.Quantity(Math.Abs(change), _item.DecimalPlaces)} {_item.UnitCode}"
        _difference.Text = If(change = 0, "The same as the system says.", If(change > 0, $"{size} more than the system says.", $"{size} less than the system says."))
    End Sub

    Protected Overrides Sub OnShown(e As EventArgs)
        MyBase.OnShown(e)
        _counted.FocusText()
    End Sub

    Protected Overrides Async Function WorkAsync() As Task
        Dim counted = Display.ReadNumber(_counted.Text)
        If Not counted.HasValue Then Throw New BusinessException("Type what you counted as a number.", Nothing)
        Await _stock.CorrectCountAsync(_item.ItemId, _item.OnHand, counted.Value, _reason.Text)
        _Corrected = $"{_item.Name} is now {Display.Quantity(counted.Value, _item.DecimalPlaces)} {_item.UnitCode}"
    End Function
End Class
