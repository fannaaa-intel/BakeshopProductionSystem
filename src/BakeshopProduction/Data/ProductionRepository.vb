Imports System.Collections.Generic
Imports System.Data
Imports System.Data.Common
Imports System.Linq
Imports System.Threading.Tasks
Imports MySqlConnector

Public Class ProductionRepository
    ''' <summary>The list never loads more rows than this. Older ones are found with the search.</summary>
    Public Const MaxRows As Integer = 200

    Private Const SelectOrder As String = "SELECT o.*, i.image_file, t.order_id, t.order_no, t.customer_name, t.due_date, t.type_name
          FROM v_production_orders o JOIN items i ON i.item_id = o.product_id JOIN v_production_types t ON t.production_id = o.production_id "
    ' Everything but the status, so the counts of all statuses can be shown
    Private Const Matches As String = "(@search = '' OR INSTR(o.production_no, @search) > 0 OR INSTR(o.product_name, @search) > 0 OR INSTR(COALESCE(t.order_no, ''), @search) > 0)
          AND (@type = '' OR t.type_code = @type)
          AND (@first IS NULL OR o.scheduled_date >= @first) AND (@last IS NULL OR o.scheduled_date <= @last)"

    Private ReadOnly _database As Database

    Public Sub New(database As Database)
        _database = database
    End Sub

    ''' <summary>Productions, newest first.</summary>
    Public Async Function GetListAsync(filter As ProductionFilter) As Task(Of ProductionList)
        Dim addParameters As Action(Of MySqlParameterCollection) =
            Sub(p)
                p.AddWithValue("@status", filter.StatusCode)
                p.AddWithValue("@type", filter.TypeCode)
                p.AddWithValue("@search", filter.Search)
                p.AddDay("@first", filter.FirstDay)
                p.AddDay("@last", filter.LastDay)
                p.AddWithValue("@max", MaxRows)
            End Sub
        Dim rows = _database.QueryAsync(SelectOrder & "WHERE (@status = '' OR o.status_code = @status) AND " & Matches &
            " ORDER BY o.production_id DESC LIMIT @max", addParameters, AddressOf Map)
        Dim counts = _database.QueryAsync("SELECT o.status_code, CAST(COUNT(*) AS SIGNED) AS found
               FROM v_production_orders o JOIN v_production_types t ON t.production_id = o.production_id WHERE " & Matches &
            " GROUP BY o.status_code", addParameters, Function(row) Tuple.Create(row.Text("status_code"), row.Number("found")))
        Await Task.WhenAll(rows, counts).ConfigureAwait(False)
        Return New ProductionList With {.Rows = rows.Result, .Counts = counts.Result.ToDictionary(Function(c) c.Item1, Function(c) c.Item2)}
    End Function

    ''' <summary>One production, or Nothing.</summary>
    Public Async Function GetAsync(productionId As Integer) As Task(Of ProductionOrder)
        Return (Await _database.QueryAsync(SelectOrder & "WHERE o.production_id = @id",
            Sub(p) p.AddWithValue("@id", productionId), AddressOf Map).ConfigureAwait(False)).FirstOrDefault()
    End Function

    ''' <summary>The pieces recorded for one production, newest first.</summary>
    Public Function GetOutputsAsync(productionId As Integer) As Task(Of List(Of ProductionOutput))
        Return _database.QueryAsync(
            "SELECT x.good_qty, x.rejected_qty, x.recorded_at, u.full_name
               FROM production_outputs x JOIN users u ON u.user_id = x.recorded_by
              WHERE x.production_id = @id ORDER BY x.output_id DESC",
            Sub(p) p.AddWithValue("@id", productionId),
            Function(row) New ProductionOutput With {.GoodQty = row.Quantity("good_qty"), .RejectedQty = row.Quantity("rejected_qty"),
                .RecordedAt = row.Moment("recorded_at").Value, .RecordedBy = row.Text("full_name")})
    End Function

    ''' <summary>What this many pieces need of each material, and what is short.</summary>
    Public Function CheckMaterialsAsync(productId As Integer, quantity As Decimal) As Task(Of List(Of MaterialCheck))
        Return _database.QueryAsync(
            "SELECT x.*, GREATEST(x.needed - x.qty_available, 0) AS short_qty
               FROM (SELECT d.material_id, d.material_code, d.material_name, d.unit_code, CAST(d.decimal_places AS SIGNED) AS decimal_places,
                            d.qty_per_batch, d.qty_available, d.can_make, @quantity / d.yield_qty AS batches,
                            fn_material_needed(d.qty_per_batch, d.yield_qty, @quantity, d.decimal_places) AS needed
                       FROM v_bom_details d
                      WHERE d.product_id = @product AND d.is_active = 1) x
              ORDER BY x.material_code",
            Sub(p)
                p.AddWithValue("@product", productId)
                p.AddWithValue("@quantity", quantity)
            End Sub,
            Function(row) New MaterialCheck With {
                .MaterialId = row.Number("material_id"), .MaterialName = row.Text("material_name"), .UnitCode = row.Text("unit_code"),
                .DecimalPlaces = row.Number("decimal_places"), .QtyPerBatch = row.Quantity("qty_per_batch"), .Needed = row.Quantity("needed"),
                .Available = row.Quantity("qty_available"), .ShortQty = row.Quantity("short_qty"), .Batches = row.Quantity("batches"),
                .EnoughFor = row.Quantity("can_make")})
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

    ''' <summary>The same for a customer order. It confirms the order too.</summary>
    Public Async Function CreateForOrderAsync(orderId As Integer, quantity As Decimal, scheduled As Date,
                                              remarks As String, userId As Integer) As Task(Of Integer)
        Dim id = Await _database.CallAsync("sp_create_order_production",
            Sub(p)
                p.AddWithValue("p_order_id", orderId)
                p.AddWithValue("p_planned_qty", quantity)
                p.AddWithValue("p_scheduled_date", scheduled.Date)
                p.AddWithValue("p_remarks", remarks)
                p.AddWithValue("p_user_id", userId)
                p.Add(New MySqlParameter("p_production_id", MySqlDbType.UInt32) With {.Direction = ParameterDirection.Output})
            End Sub).ConfigureAwait(False)
        Return Convert.ToInt32(id, Globalization.CultureInfo.InvariantCulture)
    End Function

    Public Function StartAsync(productionId As Integer, userId As Integer) As Task
        Return _database.CallAsync("sp_start_production",
            Sub(p)
                p.AddWithValue("p_production_id", productionId)
                p.AddWithValue("p_user_id", userId)
            End Sub)
    End Function

    Public Function RecordOutputAsync(productionId As Integer, good As Decimal, rejected As Decimal, userId As Integer) As Task
        Return _database.CallAsync("sp_record_output",
            Sub(p)
                p.AddWithValue("p_production_id", productionId)
                p.AddWithValue("p_good_qty", good)
                p.AddWithValue("p_rejected_qty", rejected)
                p.AddWithValue("p_user_id", userId)
            End Sub)
    End Function

    ''' <summary>Good and rejected pieces both used materials, so both count.</summary>
    Public Async Function GetCompletionAsync(productionId As Integer) As Task(Of CompletionPreview)
        Dim addId As Action(Of MySqlParameterCollection) = Sub(p) p.AddWithValue("@id", productionId)
        Dim materials = _database.QueryAsync(
            "SELECT x.*, x.qty_on_hand - x.used AS after_qty
               FROM (SELECT d.material_id, d.material_code, d.material_name, d.unit_code, CAST(d.decimal_places AS SIGNED) AS decimals, d.qty_on_hand,
                            fn_material_needed(d.qty_per_batch, d.yield_qty, o.good_qty + o.rejected_qty, d.decimal_places) AS used
                       FROM v_production_orders o JOIN v_bom_details d ON d.bom_id = o.bom_id
                      WHERE o.production_id = @id) x
              ORDER BY x.material_code", addId,
            Function(row) New MaterialUse With {
                .MaterialId = row.Number("material_id"), .MaterialName = row.Text("material_name"), .UnitCode = row.Text("unit_code"),
                .DecimalPlaces = row.Number("decimals"), .OnHand = row.Quantity("qty_on_hand"), .Used = row.Quantity("used"), .After = row.Quantity("after_qty")})
        Dim product = _database.QueryAsync(
            "SELECT s.qty_on_hand, s.qty_on_hand + o.good_qty AS after_qty
               FROM v_production_orders o JOIN v_item_stock s ON s.item_id = o.product_id WHERE o.production_id = @id", addId,
            Function(row) New CompletionPreview With {.ProductOnHand = row.Quantity("qty_on_hand"), .ProductAfter = row.Quantity("after_qty")})
        Await Task.WhenAll(materials, product).ConfigureAwait(False)
        Dim preview = product.Result.Single()
        preview.Materials = materials.Result
        Return preview
    End Function

    Public Function CompleteAsync(productionId As Integer, userId As Integer) As Task
        Return _database.CallAsync("sp_complete_production",
            Sub(p)
                p.AddWithValue("p_production_id", productionId)
                p.AddWithValue("p_user_id", userId)
            End Sub)
    End Function

    Public Function CancelAsync(productionId As Integer, reason As String, userId As Integer) As Task
        Return _database.CallAsync("sp_cancel_production",
            Sub(p)
                p.AddWithValue("p_production_id", productionId)
                p.AddWithValue("p_reason", reason)
                p.AddWithValue("p_user_id", userId)
            End Sub)
    End Function

    Private Shared Function Map(row As DbDataReader) As ProductionOrder
        Return New ProductionOrder With {
            .ProductionId = row.Number("production_id"),
            .ProductionNo = row.Text("production_no"),
            .ProductId = row.Number("product_id"),
            .ProductName = row.Text("product_name"),
            .ImageFile = row.Text("image_file"),
            .PlannedQty = row.Quantity("planned_qty"),
            .PlannedBatches = row.Quantity("planned_batches"),
            .GoodQty = row.Quantity("good_qty"),
            .RejectedQty = row.Quantity("rejected_qty"),
            .StatusCode = row.Text("status_code"),
            .StatusName = row.Text("status_name"),
            .ScheduledDate = row.Moment("scheduled_date").Value,
            .Remarks = row.Text("remarks"),
            .CreatedAt = row.Moment("created_at"), .CreatedBy = row.Text("created_by"),
            .StartedAt = row.Moment("started_at"), .StartedBy = row.Text("started_by"),
            .CompletedAt = row.Moment("completed_at"), .CompletedBy = row.Text("completed_by"),
            .CancelledAt = row.Moment("cancelled_at"), .CancelledBy = row.Text("cancelled_by"),
            .CancelReason = row.Text("cancel_reason"),
            .OrderId = row.NumberOrNothing("order_id").GetValueOrDefault(), .OrderNo = row.Text("order_no"),
            .CustomerName = row.Text("customer_name"), .DueDate = row.Moment("due_date"), .TypeName = row.Text("type_name")}
    End Function
End Class
