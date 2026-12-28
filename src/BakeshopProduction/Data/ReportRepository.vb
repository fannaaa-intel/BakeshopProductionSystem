Imports System.Collections.Generic
Imports System.Threading.Tasks
Imports MySqlConnector

Public Class ProductionReportRow
    Public Property ScheduledDate As Date
    Public Property ProductionNo As String = ""
    Public Property ProductName As String = ""
    Public Property TypeName As String = ""
    Public Property OrderNo As String = ""
    Public Property Planned As Decimal
    Public Property Good As Decimal
    Public Property Rejected As Decimal
    Public Property StatusName As String = ""
End Class

Public Class ProductReportRow
    Public Property Name As String = ""
    Public Property Price As Decimal?
    Public Property Made As Decimal
    Public Property Rejected As Decimal
    Public Property Sold As Decimal
    Public Property WrittenOff As Decimal
    Public Property OnHand As Decimal
End Class

Public Class OrderReportRow
    Public Property OrderedAt As Date
    Public Property OrderNo As String = ""
    Public Property CustomerName As String = ""
    Public Property ProductName As String = ""
    Public Property Quantity As Decimal
    Public Property Total As Decimal
    Public Property DueDate As Date
    Public Property StatusCode As String = ""
    Public Property StatusName As String = ""
End Class

Public Class InventoryReportRow
    Public Property Name As String = ""
    Public Property UnitCode As String = ""
    Public Property DecimalPlaces As Integer
    Public Property Received As Decimal
    Public Property Used As Decimal
    Public Property OtherOut As Decimal
    Public Property OnHand As Decimal
    Public Property Available As Decimal
    Public Property ReorderLevel As Decimal
    Public Property IsLow As Boolean
End Class

''' <summary>Reads for the four reports. The first and the last day both count.</summary>
Public Class ReportRepository
    Private ReadOnly _database As Database

    Public Sub New(database As Database)
        _database = database
    End Sub

    ''' <summary>Productions scheduled in these days, without the cancelled ones.</summary>
    Public Function GetProductionsAsync(firstDay As Date, lastDay As Date) As Task(Of List(Of ProductionReportRow))
        Return _database.QueryAsync(
            "SELECT o.scheduled_date, o.production_no, o.product_name, t.type_name, t.order_no, o.planned_qty, o.good_qty, o.rejected_qty, o.status_name
               FROM v_production_orders o JOIN v_production_types t ON t.production_id = o.production_id
              WHERE o.scheduled_date BETWEEN @first AND @last AND o.status_code <> 'CANCELLED'
              ORDER BY o.scheduled_date DESC, o.production_id DESC", Days(firstDay, lastDay),
            Function(row) New ProductionReportRow With {
                .ScheduledDate = row.Moment("scheduled_date").Value, .ProductionNo = row.Text("production_no"), .ProductName = row.Text("product_name"),
                .TypeName = row.Text("type_name"), .OrderNo = row.Text("order_no"), .Planned = row.Quantity("planned_qty"),
                .Good = row.Quantity("good_qty"), .Rejected = row.Quantity("rejected_qty"), .StatusName = row.Text("status_name")})
    End Function

    ''' <summary>How many orders were completed in these days.</summary>
    Public Async Function CountCompletedOrdersAsync(firstDay As Date, lastDay As Date) As Task(Of Integer)
        Return (Await _database.QueryAsync(
            "SELECT CAST(COUNT(*) AS SIGNED) AS found FROM v_customer_orders WHERE status_code = 'COMPLETED' AND completed_at >= @first AND completed_at < @last + INTERVAL 1 DAY",
            Days(firstDay, lastDay), Function(row) row.Number("found")).ConfigureAwait(False))(0)
    End Function

    ''' <summary>What came in and went out of each finished product in these days, and what is on hand now.</summary>
    Public Function GetProductsAsync(firstDay As Date, lastDay As Date) As Task(Of List(Of ProductReportRow))
        Return _database.QueryAsync(
            "SELECT s.item_name, i.unit_price, s.qty_on_hand,
                    COALESCE(m.made, 0) AS made, COALESCE(m.sold, 0) AS sold, COALESCE(m.written_off, 0) AS written_off, COALESCE(r.rejected, 0) AS rejected
               FROM v_item_stock s JOIN items i ON i.item_id = s.item_id
               LEFT JOIN (SELECT item_id, SUM(IF(type_code = 'PRODUCTION_RECEIPT', signed_qty, 0)) AS made,
                                 -SUM(IF(type_code = 'SALE_OUT', signed_qty, 0)) AS sold, -SUM(IF(type_code = 'SPOILAGE_OUT', signed_qty, 0)) AS written_off
                            FROM v_stock_movements WHERE item_type = 'FINISHED' AND moved_at >= @first AND moved_at < @last + INTERVAL 1 DAY GROUP BY item_id) m
                      ON m.item_id = s.item_id
               LEFT JOIN (SELECT product_id, SUM(rejected_qty) AS rejected FROM v_production_orders
                           WHERE completed_at >= @first AND completed_at < @last + INTERVAL 1 DAY GROUP BY product_id) r ON r.product_id = s.item_id
              WHERE s.item_type = 'FINISHED' AND (s.is_active = 1 OR m.item_id IS NOT NULL)
              ORDER BY s.item_name", Days(firstDay, lastDay),
            Function(row) New ProductReportRow With {
                .Name = row.Text("item_name"), .Price = row.QuantityOrNothing("unit_price"), .Made = row.Quantity("made"), .Rejected = row.Quantity("rejected"),
                .Sold = row.Quantity("sold"), .WrittenOff = row.Quantity("written_off"), .OnHand = row.Quantity("qty_on_hand")})
    End Function

    ''' <summary>Orders taken in these days.</summary>
    Public Function GetOrdersAsync(firstDay As Date, lastDay As Date) As Task(Of List(Of OrderReportRow))
        Return _database.QueryAsync(
            "SELECT created_at, order_no, customer_name, product_name, quantity, total, due_date, status_code, status_name
               FROM v_customer_orders WHERE created_at >= @first AND created_at < @last + INTERVAL 1 DAY ORDER BY order_id DESC", Days(firstDay, lastDay),
            Function(row) New OrderReportRow With {
                .OrderedAt = row.Moment("created_at").Value, .OrderNo = row.Text("order_no"), .CustomerName = row.Text("customer_name"),
                .ProductName = row.Text("product_name"), .Quantity = row.Quantity("quantity"), .Total = row.Quantity("total"),
                .DueDate = row.Moment("due_date").Value, .StatusCode = row.Text("status_code"), .StatusName = row.Text("status_name")})
    End Function

    ''' <summary>What came in and went out of each ingredient in these days, and what is there now.</summary>
    Public Function GetInventoryAsync(firstDay As Date, lastDay As Date) As Task(Of List(Of InventoryReportRow))
        Return _database.QueryAsync(
            "SELECT s.item_name, s.unit_code, s.decimal_places, s.qty_on_hand, s.qty_available, s.reorder_level, s.is_low,
                    COALESCE(m.received, 0) AS received, COALESCE(m.used, 0) AS used, COALESCE(m.other_out, 0) AS other_out
               FROM v_item_stock s
               LEFT JOIN (SELECT item_id, SUM(IF(signed_qty > 0, signed_qty, 0)) AS received,
                                 -SUM(IF(type_code = 'PRODUCTION_ISSUE', signed_qty, 0)) AS used,
                                 -SUM(IF(signed_qty < 0 AND type_code <> 'PRODUCTION_ISSUE', signed_qty, 0)) AS other_out
                            FROM v_stock_movements WHERE item_type = 'RAW' AND moved_at >= @first AND moved_at < @last + INTERVAL 1 DAY GROUP BY item_id) m
                      ON m.item_id = s.item_id
              WHERE s.item_type = 'RAW' AND (s.is_active = 1 OR m.item_id IS NOT NULL)
              ORDER BY s.item_name", Days(firstDay, lastDay),
            Function(row) New InventoryReportRow With {
                .Name = row.Text("item_name"), .UnitCode = row.Text("unit_code"), .DecimalPlaces = row.Number("decimal_places"),
                .Received = row.Quantity("received"), .Used = row.Quantity("used"), .OtherOut = row.Quantity("other_out"),
                .OnHand = row.Quantity("qty_on_hand"), .Available = row.Quantity("qty_available"), .ReorderLevel = row.Quantity("reorder_level"),
                .IsLow = row.Number("is_low") = 1})
    End Function

    Private Shared Function Days(firstDay As Date, lastDay As Date) As Action(Of MySqlParameterCollection)
        Return Sub(p)
                   p.AddWithValue("@first", firstDay.Date)
                   p.AddWithValue("@last", lastDay.Date)
               End Sub
    End Function
End Class
