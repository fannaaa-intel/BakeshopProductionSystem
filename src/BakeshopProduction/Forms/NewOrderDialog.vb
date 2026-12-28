Imports System.Linq
Imports System.Threading.Tasks
Imports System.Windows.Forms

''' <summary>Takes a customer order. It starts as pending.</summary>
Public Class NewOrderDialog
    Inherits ActionDialog

    Private ReadOnly _orders As OrderService
    Private ReadOnly _items As ItemService
    Private _saved As String = ""
    Private ReadOnly _customer As New AppTextBox With {.MaxLength = 100, .Hint = "Name of the person or shop"}
    Private ReadOnly _contact As New AppTextBox With {.MaxLength = 40, .Hint = "Optional"}
    Private ReadOnly _product As New AppComboBox()
    Private ReadOnly _quantity As New AppTextBox With {.MaxLength = 9}
    Private ReadOnly _due As New AppDateBox()
    Private ReadOnly _total As New Label With {.AutoSize = True, .Font = Theme.PanelTitleFont, .UseMnemonic = False}
    Private ReadOnly _remarks As New AppTextBox With {.MaxLength = 255, .Hint = "Optional"}

    Public Sub New(orders As OrderService, items As ItemService)
        MyBase.New("New order", "Save order", ButtonKind.Primary, 640)
        _orders = orders
        _items = items
        _due.SetFirstDay(Date.Today)
        AddPair("Customer", _customer, "Contact number", _contact)
        AddPair("Product", _product, "Quantity", _quantity)
        AddPair("Due date", _due, "Remarks", _remarks)
        AddRow(_total, 14)
        AllowAnother("Save and add another")
        ShowTotal()
        AddHandler _product.ChosenChanged, Sub() ShowTotal()
        AddHandler _quantity.TextChanged, Sub() ShowTotal()
    End Sub

    ''' <summary>The saved order.</summary>
    Public ReadOnly Property OrderId As Integer

    Protected Overrides ReadOnly Property WorkName As String = "Create an order"

    Protected Overrides Async Sub OnShown(e As EventArgs)
        MyBase.OnShown(e)
        _customer.FocusText()
        Try
            Dim products = (Await _items.GetProductsAsync()).Where(Function(p) p.IsActive AndAlso p.Price.HasValue).ToList()
            If IsDisposed Then Return
            _product.SetChoices(products, products.FirstOrDefault())
            If products.Count = 0 Then ShowProblem("No product has a price yet. An administrator sets it in Products.")
        Catch ex As Exception
            Dim message = AppErrors.LoadMessageFor(ex, "Read the products")
            If Not IsDisposed Then ShowProblem(message)
        End Try
    End Sub

    Private Sub ShowTotal()
        Dim product = TryCast(_product.Chosen, Item)
        Dim quantity = Display.ReadNumber(_quantity.Text)
        _total.Text = "Total " & Display.Money(If(product Is Nothing OrElse Not quantity.HasValue, 0D, product.Price.Value * quantity.Value))
    End Sub

    Protected Overrides Async Function WorkAsync() As Task
        Dim product = TryCast(_product.Chosen, Item)
        If product Is Nothing Then Throw New BusinessException("Choose a product.", Nothing)
        Dim quantity = Display.ReadNumber(_quantity.Text)
        If Not quantity.HasValue Then Throw New BusinessException("Type the quantity as a number.", Nothing)
        _OrderId = Await _orders.CreateAsync(_customer.Text, _contact.Text, product.ItemId, quantity.Value, _due.Value, _remarks.Text)
        _saved = $"{Display.Plain(quantity.Value)} {product.Name} saved for {_customer.Text.Trim()}."
    End Function

    ' One customer often wants more than one product: the name stays, ready to be typed over
    Protected Overrides Function StartAgain() As String
        _quantity.Text = ""
        _remarks.Text = ""
        _customer.FocusText()
        Return _saved
    End Function
End Class
