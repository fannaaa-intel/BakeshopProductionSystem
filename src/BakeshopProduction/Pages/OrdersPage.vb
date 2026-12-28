Imports System.Collections.Generic
Imports System.Linq
Imports System.Threading.Tasks

''' <summary>Customer orders: take, confirm, produce, complete and cancel (R9).</summary>
Public Class OrdersPage
    Inherits ListPage(Of CustomerOrder)

    Private ReadOnly _orders As OrderService
    Private ReadOnly _items As ItemService
    Private ReadOnly _canEdit As Boolean

    Public Sub New(orders As OrderService, items As ItemService, canEdit As Boolean)
        MyBase.New("Orders", "Search order or customer", If(canEdit, "New order", ""))
        _orders = orders
        _items = items
        _canEdit = canEdit
        Filters.AddChip("", "All")
        Filters.AddChip("PENDING", "Pending")
        Filters.AddChip("CONFIRMED", "Confirmed")
        Filters.AddChip("COMPLETED", "Completed")
        Filters.AddChip("CANCELLED", "Cancelled")
        Grid.AddTextColumn(NameOf(CustomerOrder.OrderNo), "Order no.", 16).MinimumWidth = Theme.Px(104)
        Grid.AddTextColumn(NameOf(CustomerOrder.CustomerName), "Customer", 22)
        Grid.AddDrawnColumn(NameOf(CustomerOrder.Product), "Product", 23)
        Grid.AddTextNumberColumn(NameOf(CustomerOrder.QuantityText), "Quantity", 12)
        Grid.AddTextNumberColumn(NameOf(CustomerOrder.TotalText), "Total", 15)
        Grid.AddTextColumn(NameOf(CustomerOrder.DueText), "Due", 15).MinimumWidth = Theme.Px(104)
        Grid.AddDrawnColumn(NameOf(CustomerOrder.Status), "Status", 18).MinimumWidth = Theme.Px(114)
        Grid.HideWhenNarrow(NameOf(CustomerOrder.TotalText), 760)
        Grid.HideWhenNarrow(NameOf(CustomerOrder.QuantityText), 640)
        FinishLayout()
    End Sub

    Public Overrides Sub Open(request As PageRequest)
        If request.OrderId <> 0 Then Want(request.OrderId)
        MyBase.Open(request)
    End Sub

    Protected Overrides Function ReadAsync() As Task(Of List(Of CustomerOrder))
        Return _orders.GetListAsync()
    End Function

    Protected Overrides Function KeyOf(row As CustomerOrder) As Integer
        Return row.OrderId
    End Function

    Protected Overrides Function LookOf(row As CustomerOrder) As String
        Return $"{row.StatusCode}|{row.ProductionStatusCode}"
    End Function

    Protected Overrides Function IsIn(row As CustomerOrder, filter As String) As Boolean
        Return filter = "" OrElse row.StatusCode = filter
    End Function

    Protected Overrides Function WordsOf(row As CustomerOrder) As String()
        Return {row.OrderNo, row.CustomerName, row.ProductName}
    End Function

    Protected Overrides ReadOnly Property NothingYet As String = "No orders yet."

    ' ---------- Details ----------

    Protected Overrides Sub ShowRow(row As CustomerOrder)
        Details.ShowHead(row.ImageFile, row.CustomerName, If(row.ContactNo = "", row.OrderNo, $"{row.OrderNo}, {row.ContactNo}"), row.Status)
        Details.ShowFacts(row.ProductName, $"{row.QuantityText} {row.UnitCode}", "Total", row.TotalText)
        Details.ShowSteps(StepsOf(row))
        Details.ShowLines($"Due {row.DueText}, {Display.Money(row.UnitPrice)} each",
            If(row.ProductionId = 0, "", $"Production {row.ProductionNo}: {Display.LowerFirst(row.ProductionStatusName)}"),
            If(row.Remarks = "", "", "Remarks: " & row.Remarks))
        If row.IsOpen Then
            If row.Available >= row.Quantity Then
                Details.ShowNote(NoteKind.Good, $"There is enough stock: **{Display.Quantity(row.Available, row.DecimalPlaces)} available.**")
            ElseIf Not row.IsBeingMade Then
                Details.ShowNote(NoteKind.Warning, $"**Only {Display.Quantity(row.Available, row.DecimalPlaces)} available.** Plan a production for this order.")
            End If
        End If
        Details.SetActions(ActionsFor(row).ToArray())
    End Sub

    Private Iterator Function ActionsFor(row As CustomerOrder) As IEnumerable(Of SideAction)
        If _canEdit AndAlso row.StatusCode = "PENDING" Then
            Yield New SideAction("Confirm order", ButtonKind.Primary, Sub() RunNow(Function() _orders.ConfirmAsync(row.OrderId), $"Order {row.OrderNo} confirmed", "Confirm an order"))
        ElseIf _canEdit AndAlso row.StatusCode = "CONFIRMED" AndAlso Not row.IsBeingMade AndAlso row.Available >= row.Quantity Then
            Yield New SideAction("Complete order", ButtonKind.Primary, Sub() AskComplete(row))
        End If
        If _canEdit AndAlso row.CanProduce Then
            Yield New SideAction("Plan production", If(row.StatusCode = "PENDING", ButtonKind.Secondary, ButtonKind.Primary),
                Sub() RequestOpen(New PageRequest With {.Page = PageName.NewProduction, .OrderId = row.OrderId}))
        ElseIf row.ProductionId <> 0 Then
            Yield New SideAction("View production", ButtonKind.Secondary, Sub() RequestOpen(New PageRequest With {.Page = PageName.Productions, .ProductionId = row.ProductionId}))
        End If
        If _canEdit AndAlso row.IsOpen AndAlso Not row.IsBeingMade Then
            Yield New SideAction("Cancel order", ButtonKind.Danger, Sub() AskCancel(row))
        End If
    End Function

    Private Shared Iterator Function StepsOf(row As CustomerOrder) As IEnumerable(Of StatusStep)
        Yield NewStep("Pending", If(row.StatusCode = "PENDING", StepState.Current, StepState.Done), row.CreatedAt, row.CreatedBy)
        If row.CancelledAt.HasValue Then
            If row.ConfirmedAt.HasValue Then Yield NewStep("Confirmed", StepState.Done, row.ConfirmedAt, row.ConfirmedBy)
            Dim cancelled = NewStep("Cancelled", StepState.Stopped, row.CancelledAt, row.CancelledBy)
            cancelled.Details.Add(row.CancelReason)
            Yield cancelled
        Else
            Yield NewStep("Confirmed", If(row.CompletedAt.HasValue, StepState.Done, If(row.ConfirmedAt.HasValue, StepState.Current, StepState.Waiting)), row.ConfirmedAt, row.ConfirmedBy)
            Yield NewStep("Completed", If(row.CompletedAt.HasValue, StepState.Done, StepState.Waiting), row.CompletedAt, row.CompletedBy)
        End If
    End Function

    Private Shared Function NewStep(title As String, state As StepState, moment As Date?, person As String) As StatusStep
        Dim item As New StatusStep With {.Title = title, .State = state}
        If moment.HasValue Then item.Details.Add($"{Display.DateAndTime(moment.Value)}, {person}")
        Return item
    End Function

    ' ---------- Changing ----------

    Protected Overrides Sub OnAdd()
        Dim dialog As New NewOrderDialog(_orders, _items)
        If ShowDialogFor(dialog, Function() If(dialog.SavedCount > 1, $"{dialog.SavedCount} orders saved as pending", "Order saved as pending")) Then Want(dialog.OrderId)
    End Sub

    Private Sub AskComplete(row As CustomerOrder)
        ShowDialogFor(New AskDialog("Complete " & row.OrderNo,
            $"{row.QuantityText} {row.ProductName} for {row.CustomerName}, {row.TotalText}. The products go out of stock and the order is closed. This cannot be undone.",
            "Complete order", ButtonKind.Primary, "Complete an order", Function(reason) _orders.CompleteAsync(row.OrderId)),
            Function() $"Order {row.OrderNo} completed")
    End Sub

    Private Sub AskCancel(row As CustomerOrder)
        ShowDialogFor(New AskDialog("Cancel " & row.OrderNo, $"{row.QuantityText} {row.ProductName} for {row.CustomerName}. Stock does not change.",
            "Cancel order", ButtonKind.Danger, "Cancel an order", Function(reason) _orders.CancelAsync(row.OrderId, reason), "Reason", "Why is it cancelled?"),
            Function() $"Order {row.OrderNo} cancelled")
    End Sub
End Class
