Imports System.Collections.Generic
Imports System.Data
Imports System.Data.Common
Imports System.Threading.Tasks
Imports MySqlConnector

Public Class OrderRepository
    ''' <summary>The list never loads more rows than this: open orders first, then the newest.</summary>
    Public Const MaxRows As Integer = 1000

    Private ReadOnly _database As Database

    Public Sub New(database As Database)
        _database = database
    End Sub

    Public Function GetListAsync() As Task(Of List(Of CustomerOrder))
        Return _database.QueryAsync(
            "SELECT x.* FROM (SELECT * FROM v_customer_orders ORDER BY status_code IN ('PENDING', 'CONFIRMED') DESC, order_id DESC LIMIT @max) x
              ORDER BY x.order_id DESC",
            Sub(p) p.AddWithValue("@max", MaxRows), AddressOf Map)
    End Function

    ''' <summary>Orders that still need a production, the earliest due date first.</summary>
    Public Function GetToProduceAsync() As Task(Of List(Of CustomerOrder))
        Return _database.QueryAsync("SELECT * FROM v_customer_orders WHERE can_produce = 1 ORDER BY due_date, order_id", Nothing, AddressOf Map)
    End Function

    ''' <summary>Saves a new order as Pending and returns its id.</summary>
    Public Async Function CreateAsync(customer As String, contact As String, productId As Integer, quantity As Decimal,
                                      dueDate As Date, remarks As String, userId As Integer) As Task(Of Integer)
        Dim id = Await _database.CallAsync("sp_create_order",
            Sub(p)
                p.AddWithValue("p_customer_name", customer)
                p.AddWithValue("p_contact_no", contact)
                p.AddWithValue("p_product_id", productId)
                p.AddWithValue("p_quantity", quantity)
                p.AddWithValue("p_due_date", dueDate.Date)
                p.AddWithValue("p_remarks", remarks)
                p.AddWithValue("p_user_id", userId)
                p.Add(New MySqlParameter("p_order_id", MySqlDbType.UInt32) With {.Direction = ParameterDirection.Output})
            End Sub).ConfigureAwait(False)
        Return Convert.ToInt32(id, Globalization.CultureInfo.InvariantCulture)
    End Function

    Public Function ConfirmAsync(orderId As Integer, userId As Integer) As Task
        Return ChangeAsync("sp_confirm_order", orderId, userId)
    End Function

    Public Function CompleteAsync(orderId As Integer, userId As Integer) As Task
        Return ChangeAsync("sp_complete_order", orderId, userId)
    End Function

    Private Function ChangeAsync(procedureName As String, orderId As Integer, userId As Integer) As Task
        Return _database.CallAsync(procedureName,
            Sub(p)
                p.AddWithValue("p_order_id", orderId)
                p.AddWithValue("p_user_id", userId)
            End Sub)
    End Function

    Public Function CancelAsync(orderId As Integer, reason As String, userId As Integer) As Task
        Return _database.CallAsync("sp_cancel_order",
            Sub(p)
                p.AddWithValue("p_order_id", orderId)
                p.AddWithValue("p_reason", reason)
                p.AddWithValue("p_user_id", userId)
            End Sub)
    End Function

    Private Shared Function Map(row As DbDataReader) As CustomerOrder
        Return New CustomerOrder With {
            .OrderId = row.Number("order_id"), .OrderNo = row.Text("order_no"),
            .CustomerName = row.Text("customer_name"), .ContactNo = row.Text("contact_no"),
            .ProductId = row.Number("product_id"), .ProductName = row.Text("product_name"), .ImageFile = row.Text("image_file"),
            .UnitCode = row.Text("unit_code"), .DecimalPlaces = row.Number("decimal_places"),
            .Quantity = row.Quantity("quantity"), .UnitPrice = row.Quantity("unit_price"), .Total = row.Quantity("total"),
            .DueDate = row.Moment("due_date").Value, .StatusCode = row.Text("status_code"), .StatusName = row.Text("status_name"),
            .Remarks = row.Text("remarks"), .Available = row.Quantity("qty_available"),
            .ProductionId = row.NumberOrNothing("production_id").GetValueOrDefault(), .ProductionNo = row.Text("production_no"),
            .ProductionStatusCode = row.Text("production_status_code"), .ProductionStatusName = row.Text("production_status_name"),
            .CanProduce = row.Number("can_produce") = 1,
            .CreatedAt = row.Moment("created_at"), .CreatedBy = row.Text("created_by"),
            .ConfirmedAt = row.Moment("confirmed_at"), .ConfirmedBy = row.Text("confirmed_by"),
            .CompletedAt = row.Moment("completed_at"), .CompletedBy = row.Text("completed_by"),
            .CancelledAt = row.Moment("cancelled_at"), .CancelledBy = row.Text("cancelled_by"), .CancelReason = row.Text("cancel_reason")}
    End Function
End Class
