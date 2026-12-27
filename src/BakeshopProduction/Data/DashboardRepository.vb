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

''' <summary>One thing that somebody did.</summary>
Public Class ActivityRow
    Public Property Source As String = ""
    Public Property SourceId As Long
    Public Property HappenedAt As Date
    Public Property Kind As String = ""
    Public Property UserId As Integer
    Public Property UserName As String = ""
    Public Property ProductionId As Integer
    Public Property LotId As Integer
    Public Property ItemName As String = ""
    Public Property UnitCode As String = ""
    Public Property DecimalPlaces As Integer
    Public Property Quantity As Decimal
    Public Property Rejected As Decimal
    Public Property Reference As String = ""
End Class

''' <summary>Reads for the dashboard. "Today" is always the day on the database server.</summary>
Public Class DashboardRepository
    Private Const BakeColumns As String =
        "SELECT v.production_id, v.production_no, v.product_name, i.image_file, v.planned_qty, v.good_qty, v.rejected_qty,
                v.status_code, v.status_name, v.scheduled_date, v.started_at, v.completed_at,
                (SELECT MAX(x.recorded_at) FROM production_outputs x WHERE x.production_id = v.production_id) AS counted_at
           FROM v_production_orders v JOIN items i ON i.item_id = v.product_id "

    Private ReadOnly _database As Database

    Public Sub New(database As Database)
        _database = database
    End Sub

    ''' <summary>The time, the figures and the counts. The lists are filled by the other calls.</summary>
    Public Async Function GetFiguresAsync() As Task(Of DashboardData)
        Dim rows = Await _database.QueryAsync(
            "SELECT NOW() AS as_of,
                    CAST(COUNT(*) AS SIGNED) AS productions,
                    CAST(COALESCE(SUM(status_code = 'PLANNED'), 0) AS SIGNED) AS planned,
                    CAST(COALESCE(SUM(status_code = 'PLANNED' AND scheduled_date < CURDATE()), 0) AS SIGNED) AS late,
                    MIN(IF(status_code = 'PLANNED' AND scheduled_date >= CURDATE(), scheduled_date, NULL)) AS next_date,
                    CAST(COALESCE(SUM(status_code = 'IN_PROGRESS'), 0) AS SIGNED) AS in_progress,
                    CAST(COALESCE(SUM(status_code = 'IN_PROGRESS' AND good_qty + rejected_qty >= planned_qty), 0) AS SIGNED) AS ready,
                    (SELECT COALESCE(SUM(good_qty), 0) FROM production_outputs WHERE recorded_at >= CURDATE()) AS good_today,
                    (SELECT COALESCE(SUM(rejected_qty), 0) FROM production_outputs WHERE recorded_at >= CURDATE()) AS rejected_today,
                    (SELECT COUNT(*) FROM v_stock_lots WHERE state_code <> 'OK') AS lots_to_watch
               FROM v_production_orders",
            Nothing,
            Function(row) New DashboardData With {
                .AsOf = row.Moment("as_of").Value,
                .HasProductions = row.Number("productions") > 0,
                .LotsToWatch = row.Number("lots_to_watch"),
                .Figures = New DashboardFigures With {
                    .Planned = row.Number("planned"),
                    .Late = row.Number("late"),
                    .NextDate = row.Moment("next_date"),
                    .InProgress = row.Number("in_progress"),
                    .Ready = row.Number("ready"),
                    .GoodToday = row.Quantity("good_today"),
                    .RejectedToday = row.Quantity("rejected_today")}}).ConfigureAwait(False)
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
            "SELECT CAST(recorded_at AS DATE) AS day, SUM(good_qty) AS good, SUM(rejected_qty) AS rejected
               FROM production_outputs
              WHERE recorded_at >= CURDATE() - INTERVAL @days DAY AND recorded_at < CURDATE() + INTERVAL 1 DAY
              GROUP BY CAST(recorded_at AS DATE)",
            Sub(p) p.AddWithValue("@days", days - 1),
            Function(row) New DashboardDay With {.Day = row.Moment("day").Value, .Good = row.Quantity("good"), .Rejected = row.Quantity("rejected")})
    End Function

    Public Function GetLowMaterialsAsync() As Task(Of List(Of LowMaterialRow))
        Return _database.QueryAsync(
            "SELECT item_id, item_name, unit_code, CAST(decimal_places AS SIGNED) AS decimal_places, qty_available, reorder_level
               FROM v_item_stock
              WHERE item_type = 'RAW' AND is_low = 1 AND is_active = 1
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

    ''' <summary>The newest steps, counts and write-offs together, newest first.</summary>
    Public Function GetActivityAsync(limit As Integer) As Task(Of List(Of ActivityRow))
        Return _database.QueryAsync(
            "SELECT a.source, a.source_id, a.happened_at, a.kind, a.user_id, us.full_name, a.production_id, a.lot_id,
                    i.item_name, u.unit_code, CAST(u.decimal_places AS SIGNED) AS decimal_places, a.quantity, a.rejected,
                    IF(a.lot_id = 0, CONCAT('PRD-', LPAD(a.production_id, 6, '0')), CONCAT('LOT-', LPAD(a.lot_id, 6, '0'))) AS reference
               FROM (
                 (SELECT 'step' AS source, h.history_id AS source_id, h.changed_at AS happened_at, s.status_code AS kind, h.changed_by AS user_id,
                         h.production_id, 0 AS lot_id, b.product_id AS item_id,
                         IF(s.status_code = 'COMPLETED', (SELECT COALESCE(SUM(x.good_qty), 0) FROM production_outputs x WHERE x.production_id = h.production_id), o.planned_qty) AS quantity,
                         0 AS rejected
                    FROM production_status_history h
                    JOIN production_statuses s ON s.status_id = h.status_id
                    JOIN production_orders o ON o.production_id = h.production_id
                    JOIN boms b ON b.bom_id = o.bom_id
                   ORDER BY h.changed_at DESC, h.history_id DESC LIMIT @limit)
                 UNION ALL
                 (SELECT 'count', c.output_id, c.recorded_at, 'COUNTED', c.recorded_by, c.production_id, 0, b.product_id, c.good_qty, c.rejected_qty
                    FROM production_outputs c
                    JOIN production_orders o ON o.production_id = c.production_id
                    JOIN boms b ON b.bom_id = o.bom_id
                   ORDER BY c.recorded_at DESC, c.output_id DESC LIMIT @limit)
                 UNION ALL
                 (SELECT 'stock', m.movement_id, m.moved_at, 'WRITTEN_OFF', m.moved_by, 0, m.lot_id, l.item_id, m.quantity, 0
                    FROM stock_movements m
                    JOIN movement_types t ON t.movement_type_id = m.movement_type_id
                    JOIN stock_lots l ON l.lot_id = m.lot_id
                   WHERE t.type_code = 'SPOILAGE_OUT'
                   ORDER BY m.moved_at DESC, m.movement_id DESC LIMIT @limit)
               ) a
               JOIN users us ON us.user_id = a.user_id
               JOIN items i ON i.item_id = a.item_id
               JOIN units u ON u.unit_id = i.unit_id
              ORDER BY a.happened_at DESC, FIELD(a.kind, 'COMPLETED', 'CANCELLED', 'COUNTED', 'IN_PROGRESS', 'PLANNED', 'WRITTEN_OFF'), a.source_id DESC
              LIMIT @limit",
            Sub(p) p.AddWithValue("@limit", limit),
            Function(row) New ActivityRow With {
                .Source = row.Text("source"), .SourceId = row.GetInt64(row.GetOrdinal("source_id")), .HappenedAt = row.Moment("happened_at").Value,
                .Kind = row.Text("kind"), .UserId = row.Number("user_id"), .UserName = row.Text("full_name"),
                .ProductionId = row.Number("production_id"), .LotId = row.Number("lot_id"),
                .ItemName = row.Text("item_name"), .UnitCode = row.Text("unit_code"), .DecimalPlaces = row.Number("decimal_places"),
                .Quantity = row.Quantity("quantity"), .Rejected = row.Quantity("rejected"), .Reference = row.Text("reference")})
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
            .ScheduledDate = row.Moment("scheduled_date").Value,
            .StartedAt = row.Moment("started_at"),
            .CountedAt = row.Moment("counted_at"),
            .CompletedAt = row.Moment("completed_at")}
    End Function
End Class
