Imports System.Collections.Generic
Imports System.Data
Imports System.Data.Common
Imports System.Threading.Tasks
Imports MySqlConnector

Public Class ProductionRepository
    Private ReadOnly _database As Database

    Public Sub New(database As Database)
        _database = database
    End Sub

    ''' <summary>All productions, newest first.</summary>
    Public Function GetAllAsync() As Task(Of List(Of ProductionOrder))
        Return _database.QueryAsync("SELECT * FROM v_production_orders ORDER BY production_id DESC", Nothing, AddressOf Map)
    End Function

    ''' <summary>Saves a new production as Planned and returns its id.</summary>
    Public Async Function CreateAsync(productId As Integer, quantity As Decimal, scheduled As Date,
                                      remarks As String, userId As Integer) As Task(Of Integer)
        Dim id = Await _database.CallAsync("sp_create_production",
            Sub(p)
                p.AddWithValue("p_product_id", productId)
                p.AddWithValue("p_planned_qty", quantity)
                p.AddWithValue("p_scheduled_date", scheduled.Date)
                p.AddWithValue("p_remarks", remarks)
                p.AddWithValue("p_user_id", userId)
                p.Add(New MySqlParameter("p_production_id", MySqlDbType.UInt32) With {.Direction = ParameterDirection.Output})
            End Sub).ConfigureAwait(False)
        Return Convert.ToInt32(id, Globalization.CultureInfo.InvariantCulture)
    End Function

    Private Shared Function Map(row As DbDataReader) As ProductionOrder
        Return New ProductionOrder With {
            .ProductionId = row.Number("production_id"),
            .ProductionNo = row.Text("production_no"),
            .ProductName = row.Text("product_name"),
            .PlannedQty = row.Quantity("planned_qty"),
            .GoodQty = row.Quantity("good_qty"),
            .RejectedQty = row.Quantity("rejected_qty"),
            .StatusCode = row.Text("status_code"),
            .StatusName = row.Text("status_name"),
            .ScheduledDate = row.Moment("scheduled_date").Value,
            .CreatedAt = row.Moment("created_at"), .CreatedBy = row.Text("created_by"),
            .StartedAt = row.Moment("started_at"), .StartedBy = row.Text("started_by"),
            .CompletedAt = row.Moment("completed_at"), .CompletedBy = row.Text("completed_by"),
            .CancelledAt = row.Moment("cancelled_at"), .CancelledBy = row.Text("cancelled_by"),
            .CancelReason = row.Text("cancel_reason")}
    End Function
End Class
