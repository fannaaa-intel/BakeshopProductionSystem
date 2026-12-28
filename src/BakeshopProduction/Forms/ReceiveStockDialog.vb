Imports System.Collections.Generic
Imports System.Drawing
Imports System.Linq
Imports System.Threading.Tasks
Imports System.Windows.Forms

''' <summary>Adds delivered stock as a new lot. A whole delivery can be typed in, one ingredient after the other.</summary>
Public Class ReceiveStockDialog
    Inherits ActionDialog

    Private ReadOnly _stock As StockService
    Private ReadOnly _items As ItemService
    Private ReadOnly _first As Item
    Private ReadOnly _ingredient As New AppComboBox()
    Private ReadOnly _quantity As New AppTextBox With {.MaxLength = 12}
    Private ReadOnly _expiry As New AppDateBox()
    Private ReadOnly _remarks As New AppTextBox With {.MaxLength = 255, .Hint = "Optional, for example the supplier"}
    Private ReadOnly _now As New Label With {.AutoSize = True, .ForeColor = Theme.Muted, .UseMnemonic = False}
    Private _all As New List(Of Item)

    Public Sub New(stock As StockService, items As ItemService, first As Item)
        MyBase.New("Receive stock", "Receive stock", ButtonKind.Primary, 640)
        _stock = stock
        _items = items
        _first = first
        AddPair("Ingredient", _ingredient, "Quantity", _quantity)
        AddRow(_now, 14)
        _expiry.SetFirstDay(Date.Today)
        _expiry.MakeOptional("Does not expire")
        AddPair("Expiry date on the package", _expiry, "Remarks", _remarks)
        AllowAnother("Receive and add another")
        AddHandler _ingredient.ChosenChanged, Sub() ShowNow()
        FillList({first}, first.ItemId)
    End Sub

    ''' <summary>What came in last, for the message.</summary>
    Public ReadOnly Property Received As String = ""

    Protected Overrides ReadOnly Property WorkName As String = "Receive stock"

    Private ReadOnly Property Chosen As Item
        Get
            Dim choice = TryCast(_ingredient.Chosen, Choice)
            Return If(choice Is Nothing, Nothing, _all.FirstOrDefault(Function(i) i.ItemId = choice.Id))
        End Get
    End Property

    Private Sub FillList(items As IEnumerable(Of Item), chosenId As Integer)
        _all = items.ToList()
        Dim choices = _all.Select(Function(i) New Choice(i.ItemId, i.Name)).ToList()
        _ingredient.SetChoices(choices, choices.FirstOrDefault(Function(c) c.Id = chosenId))
        ShowNow()
    End Sub

    Private Sub ShowNow()
        Dim item = Chosen
        _now.Text = If(item Is Nothing, "Choose an ingredient.", $"Counted in {item.UnitCode}. {item.OnHandText} {item.UnitCode} on hand now. This becomes a new lot.")
    End Sub

    Protected Overrides Async Sub OnShown(e As EventArgs)
        MyBase.OnShown(e)
        _quantity.FocusText()
        Await ReadItemsAsync()
    End Sub

    ' The first ingredient is already there, so the window can be used at once
    Private Async Function ReadItemsAsync() As Task
        Try
            Dim items = (Await _items.GetIngredientsAsync()).Where(Function(i) i.IsActive).ToList()
            If IsDisposed Then Return
            Dim now = Chosen
            FillList(items, If(now Is Nothing, _first.ItemId, now.ItemId))
        Catch ex As Exception
            Dim message = AppErrors.LoadMessageFor(ex, "Read the ingredients")
            If Not IsDisposed Then ShowProblem(message)
        End Try
    End Function

    Protected Overrides Async Function WorkAsync() As Task
        Dim item = Chosen
        If item Is Nothing Then Throw New BusinessException("Choose an ingredient.", Nothing)
        Dim quantity = Display.ReadNumber(_quantity.Text)
        If Not quantity.HasValue Then Throw New BusinessException("Type the quantity as a number.", Nothing)
        Await _stock.ReceiveAsync(item.ItemId, quantity.Value, _expiry.Day, _remarks.Text)
        _Received = $"{Display.Quantity(quantity.Value, item.DecimalPlaces)} {item.UnitCode} of {item.Name}"
    End Function

    ' The remarks stay: the supplier is the same for the whole delivery. The expiry date must be typed for each one.
    Protected Overrides Function StartAgain() As String
        _quantity.Text = ""
        _expiry.Day = Nothing
        _ingredient.SelectNextControl(Nothing, True, True, True, False)
        Dim reading = ReadItemsAsync()
        Return Received & " received."
    End Function
End Class
