Imports System.Collections.Generic
Imports System.Data
Imports System.Threading.Tasks
Imports MySqlConnector

''' <summary>Ingredients and finished products.</summary>
Public Class ItemRepository
    Private ReadOnly _database As Database

    Public Sub New(database As Database)
        _database = database
    End Sub

    ''' <summary>All ingredients, or all finished products. The ones not in use come last.</summary>
    Public Function GetListAsync(products As Boolean) As Task(Of List(Of Item))
        Return ReadAsync(If(products, "FINISHED", "RAW"))
    End Function

    ''' <summary>Everything that has stock: the products first, then the ingredients.</summary>
    Public Function GetAllAsync() As Task(Of List(Of Item))
        Return ReadAsync("")
    End Function

    Private Function ReadAsync(itemType As String) As Task(Of List(Of Item))
        Return _database.QueryAsync(
            "SELECT s.item_id, s.item_code, s.item_name, s.item_type, s.image_file, i.unit_id, s.unit_code, s.decimal_places, s.qty_on_hand, s.qty_expired,
                    s.qty_committed, s.qty_available, s.reorder_level, s.is_low, s.shelf_life_days, i.unit_price, s.is_active,
                    EXISTS (SELECT 1 FROM boms b WHERE b.product_id = i.item_id AND b.is_active = 1) AS has_recipe
               FROM v_item_stock s JOIN items i ON i.item_id = s.item_id
              WHERE @type = '' OR s.item_type = @type
              ORDER BY s.is_active DESC, s.item_type = 'RAW', s.item_code",
            Sub(p) p.AddWithValue("@type", itemType),
            Function(row) New Item With {
                .ItemId = row.Number("item_id"), .Code = row.Text("item_code"), .Name = row.Text("item_name"), .ImageFile = row.Text("image_file"),
                .IsProduct = row.Text("item_type") = "FINISHED", .UnitId = row.Number("unit_id"), .UnitCode = row.Text("unit_code"), .DecimalPlaces = row.Number("decimal_places"),
                .OnHand = row.Quantity("qty_on_hand"), .Expired = row.Quantity("qty_expired"), .SetAside = row.Quantity("qty_committed"),
                .Available = row.Quantity("qty_available"), .ReorderLevel = row.Quantity("reorder_level"), .IsLow = row.Number("is_low") = 1,
                .ShelfLifeDays = row.NumberOrNothing("shelf_life_days"), .Price = row.QuantityOrNothing("unit_price"),
                .IsActive = row.Number("is_active") = 1, .HasRecipe = row.Number("has_recipe") = 1})
    End Function

    Public Function GetUnitsAsync() As Task(Of List(Of Choice))
        Return _database.QueryAsync("SELECT unit_id, CONCAT(unit_name, ' (', unit_code, ')') AS name FROM units ORDER BY unit_name", Nothing,
            Function(row) New Choice(row.Number("unit_id"), row.Text("name")))
    End Function

    Public Function SaveAsync(item As ItemInput, userId As Integer) As Task
        Return _database.CallAsync("sp_save_item",
            Sub(p)
                p.AddWithValue("p_item_id", If(item.ItemId = 0, DBNull.Value, CObj(item.ItemId)))
                p.AddWithValue("p_item_type", If(item.IsProduct, "FINISHED", "RAW"))
                p.AddWithValue("p_item_name", item.Name)
                p.AddWithValue("p_unit_id", item.UnitId)
                p.AddWithValue("p_reorder_level", item.ReorderLevel)
                p.AddWithValue("p_shelf_life_days", If(item.ShelfLifeDays.HasValue, CObj(item.ShelfLifeDays.Value), DBNull.Value))
                p.AddWithValue("p_unit_price", If(item.Price.HasValue, CObj(item.Price.Value), DBNull.Value))
                p.AddWithValue("p_user_id", userId)
                p.Add(New MySqlParameter("p_saved_id", MySqlDbType.UInt32) With {.Direction = ParameterDirection.Output})
            End Sub)
    End Function

    ''' <summary>True if the item was deleted. False if it has history, so it was only taken out of use.</summary>
    Public Async Function RemoveAsync(itemId As Integer, userId As Integer) As Task(Of Boolean)
        Dim deleted = Await _database.CallAsync("sp_remove_item",
            Sub(p)
                p.AddWithValue("p_item_id", itemId)
                p.AddWithValue("p_user_id", userId)
                p.Add(New MySqlParameter("p_was_deleted", MySqlDbType.Byte) With {.Direction = ParameterDirection.Output})
            End Sub).ConfigureAwait(False)
        Return Convert.ToInt32(deleted, Globalization.CultureInfo.InvariantCulture) = 1
    End Function

    Public Function UseAgainAsync(itemId As Integer, userId As Integer) As Task
        Return _database.CallAsync("sp_use_item_again",
            Sub(p)
                p.AddWithValue("p_item_id", itemId)
                p.AddWithValue("p_user_id", userId)
            End Sub)
    End Function
End Class
