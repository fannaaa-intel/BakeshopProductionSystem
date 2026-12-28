Imports System.Collections.Generic
Imports System.Data.Common
Imports System.Linq
Imports System.Threading.Tasks

''' <summary>One low material, as it is in v_item_stock.</summary>
Public Class LowMaterialRow
    Public Property ItemId As Integer
    Public Property ItemName As String = ""
    Public Property UnitCode As String = ""
    Public Property DecimalPlaces As Integer
    Public Property Available As Decimal
    Public Property ReorderLevel As Decimal
End Class

''' <summary>One lot from v_stock_lots.</summary>
Public Class LotRow
    Public Property LotId As Integer
    Public Property LotNo As String = ""
    Public Property ItemId As Integer
    Public Property ItemName As String = ""
    Public Property UnitCode As String = ""
    Public Property DecimalPlaces As Integer
    Public Property OnHand As Decimal
    Public Property DaysLeft As Integer
    Public Property StateCode As String = ""
End Class

''' <summary>Reads for the dashboard. "Today" is always the day on the database server.</summary>
Public Class DashboardRepository
    Private Const BakeColumns As String =
        "SELECT v.production_id, v.production_no, v.product_name, i.image_file, v.planned_qty, v.good_qty, v.rejected_qty,
                v.status_code, v.status_name, v.scheduled_date, v.started_at, v.completed_at, t.type_name,
                (SELECT MAX(x.recorded_at) FROM production_outputs x WHERE x.production_id = v.production_id) AS counted_at
           FROM v_production_orders v JOIN items i ON i.item_id = v.product_id JOIN v_production_types t ON t.production_id = v.production_id "
    ' Out of stock counts as low, also for a material without a low stock level
    Private Const LowItems As String = "item_type = 'RAW' AND is_active = 1 AND (is_low = 1 OR qty_available <= 0)"

    Private ReadOnly _database As Database

    Public Sub New(database As Database)
        _database = database
    End Sub

    ''' <summary>The time, the figures and the counts. The lists are filled by the other calls.</summary>
    Public Async Function GetFiguresAsync() As Task(Of DashboardData)
        Dim rows = Await _database.QueryAsync(
            "SELECT NOW() AS as_of, c.shop_name, p.*, o.*, m.*,
                    (SELECT COALESCE(SUM(good_qty), 0) FROM production_outputs WHERE recorded_at >= CURDATE()) AS good_today,
                    (SELECT COALESCE(SUM(rejected_qty), 0) FROM production_outputs WHERE recorded_at >= CURDATE()) AS rejected_today,
                    (SELECT COUNT(*) FROM v_stock_lots WHERE state_code <> 'OK') AS lots_to_watch
               FROM company_info c
               JOIN (SELECT COUNT(*) AS productions, COALESCE(SUM(status_code = 'IN_PROGRESS'), 0) AS in_progress FROM v_production_orders) p
               JOIN (SELECT COALESCE(SUM(status_code = 'PENDING'), 0) AS pending_orders,
                            MIN(IF(status_code = 'PENDING', due_date, NULL)) AS next_due,
                            COALESCE(SUM(status_code = 'COMPLETED' AND completed_at >= CURDATE()), 0) AS orders_today,
                            COALESCE(SUM(IF(status_code = 'COMPLETED' AND completed_at >= CURDATE(), total, 0)), 0) AS revenue_today
                       FROM v_customer_orders) o
               JOIN (SELECT COUNT(*) AS low_items, COALESCE(SUM(qty_available <= 0), 0) AS out_items
                       FROM v_item_stock WHERE " & LowItems & ") m",
            Nothing,
            Function(row) New DashboardData With {
                .AsOf = row.Moment("as_of").Value,
                .ShopName = row.Text("shop_name"),
                .HasProductions = row.Number("productions") > 0,
                .InProgress = row.Number("in_progress"),
                .LotsToWatch = row.Number("lots_to_watch"),
                .Figures = New DashboardFigures With {
                    .GoodToday = row.Quantity("good_today"),
                    .RejectedToday = row.Quantity("rejected_today"),
                    .PendingOrders = row.Number("pending_orders"),
                    .NextDue = row.Moment("next_due"),
                    .LowItems = row.Number("low_items"),
                    .OutItems = row.Number("out_items"),
                    .OrdersToday = row.Number("orders_today"),
                    .RevenueToday = row.Quantity("revenue_today")}}).ConfigureAwait(False)
        Return rows.Single()
    End Function

    ''' <summary>In progress, still to start today or earlier, and completed today.</summary>
    Public Function GetTodaysBakesAsync() As Task(Of List(Of DashboardBake))
        Return _database.QueryAsync(BakeColumns &
            "WHERE v.status_code = 'IN_PROGRESS'
                OR (v.status_code = 'PLANNED' AND v.scheduled_date <= CURDATE())
                OR (v.status_code = 'COMPLETED' AND v.completed_at >= CURDATE())
             ORDER BY FIELD(v.status_code, 'IN_PROGRESS', 'PLANNED', 'COMPLETED'), v.scheduled_date, v.production_id",
            Nothing, AddressOf MapBake)
    End Function

    ''' <summary>The first ones planned after today.</summary>
    Public Function GetNextBakesAsync(limit As Integer) As Task(Of List(Of DashboardBake))
        Return _database.QueryAsync(BakeColumns &
            "WHERE v.status_code = 'PLANNED' AND v.scheduled_date > CURDATE()
             ORDER BY v.scheduled_date, v.production_id LIMIT @limit",
            Sub(p) p.AddWithValue("@limit", limit), AddressOf MapBake)
    End Function

    ''' <summary>Pieces counted on each of the last days. Days without any are not in the list.</summary>
    Public Function GetDaysAsync(days As Integer) As Task(Of List(Of DashboardDay))
        Return _database.QueryAsync(
            "SELECT CAST(x.recorded_at AS DATE) AS day, SUM(IF(o.order_id IS NULL, x.good_qty, 0)) AS planned,
                    SUM(IF(o.order_id IS NULL, 0, x.good_qty)) AS for_orders, SUM(x.rejected_qty) AS rejected
               FROM production_outputs x JOIN production_orders o ON o.production_id = x.production_id
              WHERE x.recorded_at >= CURDATE() - INTERVAL @days DAY AND x.recorded_at < CURDATE() + INTERVAL 1 DAY
              GROUP BY CAST(x.recorded_at AS DATE)",
            Sub(p) p.AddWithValue("@days", days - 1),
            Function(row) New DashboardDay With {.Day = row.Moment("day").Value, .Planned = row.Quantity("planned"), .ForOrders = row.Quantity("for_orders"), .Rejected = row.Quantity("rejected")})
    End Function

    Public Function GetLowMaterialsAsync() As Task(Of List(Of LowMaterialRow))
        Return _database.QueryAsync(
            "SELECT item_id, item_name, unit_code, CAST(decimal_places AS SIGNED) AS decimal_places, qty_available, reorder_level
               FROM v_item_stock
              WHERE " & LowItems & "
              ORDER BY qty_available / NULLIF(reorder_level, 0), item_name",
            Nothing,
            Function(row) New LowMaterialRow With {
                .ItemId = row.Number("item_id"), .ItemName = row.Text("item_name"), .UnitCode = row.Text("unit_code"),
                .DecimalPlaces = row.Number("decimal_places"), .Available = row.Quantity("qty_available"), .ReorderLevel = row.Quantity("reorder_level")})
    End Function

    ''' <summary>Material lots that are expired or expiring soon, the oldest date first.</summary>
    Public Function GetMaterialLotsToWatchAsync() As Task(Of List(Of LotRow))
        Return _database.QueryAsync(
            "SELECT lot_id, lot_no, item_id, item_name, unit_code, CAST(decimal_places AS SIGNED) AS decimal_places,
                    qty_on_hand, CAST(days_left AS SIGNED) AS days_left, state_code
               FROM v_stock_lots
              WHERE item_type = 'RAW' AND state_code <> 'OK'
              ORDER BY expiry_date, lot_id",
            Nothing,
            Function(row) New LotRow With {
                .LotId = row.Number("lot_id"), .LotNo = row.Text("lot_no"), .ItemId = row.Number("item_id"), .ItemName = row.Text("item_name"),
                .UnitCode = row.Text("unit_code"), .DecimalPlaces = row.Number("decimal_places"), .OnHand = row.Quantity("qty_on_hand"),
                .DaysLeft = row.Number("days_left"), .StateCode = row.Text("state_code")})
    End Function

    ''' <summary>The newest productions, whatever their status.</summary>
    Public Function GetRecentAsync(limit As Integer) As Task(Of List(Of DashboardBake))
        Return _database.QueryAsync(BakeColumns & "ORDER BY v.production_id DESC LIMIT @limit", Sub(p) p.AddWithValue("@limit", limit), AddressOf MapBake)
    End Function

    ''' <summary>Completed in the last day, and by whom.</summary>
    Public Function GetCompletedAsync() As Task(Of List(Of CompletedProduction))
        Return _database.QueryAsync(
            "SELECT h.production_id, CONCAT('PRD-', LPAD(h.production_id, 6, '0')) AS production_no, h.changed_by
               FROM production_status_history h JOIN production_statuses s ON s.status_id = h.status_id
              WHERE s.status_code = 'COMPLETED' AND h.changed_at >= NOW() - INTERVAL 1 DAY
              ORDER BY h.changed_at DESC",
            Nothing,
            Function(row) New CompletedProduction With {.ProductionId = row.Number("production_id"), .ProductionNo = row.Text("production_no"), .UserId = row.Number("changed_by")})
    End Function

    Private Shared Function MapBake(row As DbDataReader) As DashboardBake
        Return New DashboardBake With {
            .ProductionId = row.Number("production_id"),
            .ProductionNo = row.Text("production_no"),
            .ProductName = row.Text("product_name"),
            .ImageFile = row.Text("image_file"),
            .Planned = row.Quantity("planned_qty"),
            .Good = row.Quantity("good_qty"),
            .Rejected = row.Quantity("rejected_qty"),
            .StatusCode = row.Text("status_code"),
            .StatusName = row.Text("status_name"),
            .TypeName = row.Text("type_name"),
            .ScheduledDate = row.Moment("scheduled_date").Value,
            .StartedAt = row.Moment("started_at"),
            .CountedAt = row.Moment("counted_at"),
            .CompletedAt = row.Moment("completed_at")}
    End Function
End Class
