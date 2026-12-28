Imports System.Collections.Generic
Imports System.Data
Imports System.Linq
Imports System.Threading.Tasks
Imports MySqlConnector

Public Class StockRepository
    ''' <summary>The movements page never loads more rows than this. Older ones are found with the search.</summary>
    Public Const MaxRows As Integer = 200

    Private ReadOnly _database As Database

    Public Sub New(database As Database)
        _database = database
    End Sub

    ''' <summary>Movements, newest first. The filter is empty, USED, MADE, RECEIVED or TAKEN. Item 0 means all items. Without a first day, all days.</summary>
    Public Async Function GetMovementsAsync(filter As String, itemId As Integer, search As String, firstDay As Date?) As Task(Of MovementList)
        Const Matches = " FROM v_stock_movements m
              WHERE (@filter = '' OR @filter = CASE m.type_code WHEN 'PRODUCTION_ISSUE' THEN 'USED' WHEN 'PRODUCTION_RECEIPT' THEN 'MADE'
                                                    ELSE IF(m.signed_qty > 0, 'RECEIVED', 'TAKEN') END)
                AND (@item = 0 OR m.item_id = @item)
                AND (@search = '' OR INSTR(m.item_name, @search) > 0 OR INSTR(m.lot_no, @search) > 0
                     OR INSTR(COALESCE(m.production_no, ''), @search) > 0 OR INSTR(COALESCE(m.remarks, ''), @search) > 0)
                AND (@first IS NULL OR m.moved_at >= @first)"
        Dim addParameters As Action(Of MySqlParameterCollection) =
            Sub(p)
                p.AddWithValue("@filter", filter)
                p.AddWithValue("@item", itemId)
                p.AddWithValue("@search", search)
                p.AddWithValue("@first", If(firstDay.HasValue, CObj(firstDay.Value.Date), DBNull.Value))
                p.AddWithValue("@max", MaxRows)
            End Sub
        Dim rows = _database.QueryAsync(
            "SELECT x.*, i.image_file FROM (SELECT CAST(m.movement_id AS SIGNED) AS id, m.moved_at, m.item_id, m.item_name, m.unit_code,
                    CAST(m.decimal_places AS SIGNED) AS decimals, m.lot_no, m.expiry_date, m.type_name, m.signed_qty, m.production_no, m.moved_by, m.remarks" &
            Matches & " ORDER BY m.moved_at DESC, m.movement_id DESC LIMIT @max) x
               JOIN items i ON i.item_id = x.item_id ORDER BY x.moved_at DESC, x.id DESC",
            addParameters,
            Function(row) New StockMovement With {
                .MovementId = row.Number("id"), .MovedAt = row.Moment("moved_at").Value, .ItemName = row.Text("item_name"), .ImageFile = row.Text("image_file"),
                .UnitCode = row.Text("unit_code"), .DecimalPlaces = row.Number("decimals"), .LotNo = row.Text("lot_no"), .ExpiryDate = row.Moment("expiry_date"),
                .TypeName = row.Text("type_name"), .SignedQty = row.Quantity("signed_qty"), .ProductionNo = row.Text("production_no"),
                .MovedBy = row.Text("moved_by"), .Remarks = row.Text("remarks")})
        Dim total = _database.QueryAsync("SELECT CAST(COUNT(*) AS SIGNED) AS found" & Matches, addParameters, Function(row) row.Number("found"))
        Await Task.WhenAll(rows, total).ConfigureAwait(False)
        Return New MovementList With {.Rows = rows.Result, .Total = total.Result.Single()}
    End Function

    ''' <summary>Every lot with something left. What expires first is on top.</summary>
    Public Function GetLotsAsync() As Task(Of List(Of StockLot))
        Return _database.QueryAsync(
            "SELECT l.lot_id, l.lot_no, l.item_id, l.item_code, l.item_name, s.image_file, l.unit_code, CAST(l.decimal_places AS SIGNED) AS decimals,
                    l.qty_on_hand, l.received_date, l.expiry_date, CAST(l.days_left AS SIGNED) AS days_left, l.state_code,
                    s.qty_on_hand AS item_on_hand, s.qty_committed, s.qty_available, CAST(s.is_low AS SIGNED) AS is_low
               FROM v_stock_lots l JOIN v_item_stock s ON s.item_id = l.item_id
              ORDER BY l.expiry_date IS NULL, l.expiry_date, l.item_name, l.lot_id",
            Nothing,
            Function(row) New StockLot With {
                .LotId = row.Number("lot_id"), .LotNo = row.Text("lot_no"), .ItemId = row.Number("item_id"), .ItemCode = row.Text("item_code"),
                .ItemName = row.Text("item_name"), .ImageFile = row.Text("image_file"), .UnitCode = row.Text("unit_code"), .DecimalPlaces = row.Number("decimals"),
                .OnHand = row.Quantity("qty_on_hand"), .ReceivedDate = row.Moment("received_date").Value, .ExpiryDate = row.Moment("expiry_date"),
                .DaysLeft = row.NumberOrNothing("days_left"), .StateCode = row.Text("state_code"), .ItemOnHand = row.Quantity("item_on_hand"),
                .ItemSetAside = row.Quantity("qty_committed"), .ItemAvailable = row.Quantity("qty_available"), .IsLow = row.Number("is_low") = 1})
    End Function

    ''' <summary>Adds a new lot. Without an expiry date, an ingredient does not expire, and a product gets the date of its shelf life.</summary>
    Public Function ReceiveAsync(itemId As Integer, isProduct As Boolean, quantity As Decimal, expiry As Date?, remarks As String, userId As Integer) As Task
        Return _database.CallAsync("sp_receive_stock",
            Sub(p)
                p.AddWithValue("p_item_id", itemId)
                p.AddWithValue("p_type_code", If(isProduct, "ADJUST_IN", "PURCHASE_IN"))
                p.AddWithValue("p_quantity", quantity)
                p.AddDay("p_expiry_date", expiry)
                p.AddWithValue("p_remarks", remarks)
                p.AddWithValue("p_user_id", userId)
                p.Add(New MySqlParameter("p_lot_id", MySqlDbType.UInt32) With {.Direction = ParameterDirection.Output})
            End Sub)
    End Function

    ''' <summary>Takes an item out of stock. The lot that expires first goes first.</summary>
    Public Function TakeOutAsync(itemId As Integer, quantity As Decimal, reason As String, userId As Integer) As Task
        Return _database.CallAsync("sp_stock_out",
            Sub(p)
                p.AddWithValue("p_item_id", itemId)
                p.AddWithValue("p_quantity", quantity)
                p.AddWithValue("p_reason", reason)
                p.AddWithValue("p_user_id", userId)
            End Sub)
    End Function

    ''' <summary>Makes the stock equal to what was counted. Refused if it is not "seen" any more.</summary>
    Public Function CorrectCountAsync(itemId As Integer, seen As Decimal, counted As Decimal, reason As String, userId As Integer) As Task
        Return _database.CallAsync("sp_correct_count",
            Sub(p)
                p.AddWithValue("p_item_id", itemId)
                p.AddWithValue("p_seen", seen)
                p.AddWithValue("p_counted", counted)
                p.AddWithValue("p_reason", reason)
                p.AddWithValue("p_user_id", userId)
            End Sub)
    End Function

    Public Function WriteOffAsync(lotId As Integer, quantity As Decimal, reason As String, userId As Integer) As Task
        Return _database.CallAsync("sp_write_off_stock",
            Sub(p)
                p.AddWithValue("p_lot_id", lotId)
                p.AddWithValue("p_quantity", quantity)
                p.AddWithValue("p_reason", reason)
                p.AddWithValue("p_user_id", userId)
            End Sub)
    End Function
End Class
