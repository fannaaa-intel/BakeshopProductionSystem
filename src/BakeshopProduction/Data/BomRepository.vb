Imports System.Collections.Generic
Imports System.Linq
Imports System.Threading.Tasks

Public Class BomRepository
    Private ReadOnly _database As Database

    Public Sub New(database As Database)
        _database = database
    End Sub

    ''' <summary>All finished products in use, each with its active recipe and the stock of every material.</summary>
    Public Async Function GetRecipesAsync() As Task(Of List(Of ProductRecipe))
        Dim productsTask = _database.QueryAsync(
            "SELECT i.item_id, i.item_code, i.item_name, i.image_file, COALESCE(b.version_no, 0) AS version_no, COALESCE(b.yield_qty, 0) AS yield_qty
               FROM items i
               LEFT JOIN boms b ON b.product_id = i.item_id AND b.is_active = 1
              WHERE i.item_type = 'FINISHED' AND i.is_active = 1
              ORDER BY i.item_code",
            Nothing,
            Function(row) New ProductRecipe With {
                .ProductId = row.Number("item_id"), .ProductCode = row.Text("item_code"), .ProductName = row.Text("item_name"),
                .ImageFile = row.Text("image_file"), .VersionNo = row.Number("version_no"), .BatchSize = row.Quantity("yield_qty")})
        Dim materialsTask = _database.QueryAsync(
            "SELECT d.product_id, d.material_id, d.material_code, d.material_name, d.unit_code, CAST(d.decimal_places AS SIGNED) AS decimal_places,
                    d.qty_per_batch, d.qty_on_hand, d.qty_available, d.can_make, CAST(s.is_low AS SIGNED) AS is_low,
                    CAST(e.days_left AS SIGNED) AS days_left
               FROM v_bom_details d
               JOIN v_item_stock s ON s.item_id = d.material_id
               LEFT JOIN (SELECT item_id, MIN(days_left) AS days_left FROM v_stock_lots WHERE state_code = 'EXPIRING_SOON' GROUP BY item_id) e
                      ON e.item_id = d.material_id
              WHERE d.is_active = 1
              ORDER BY d.product_id, d.material_code",
            Nothing,
            Function(row) Tuple.Create(row.Number("product_id"), New RecipeMaterial With {
                .MaterialId = row.Number("material_id"), .MaterialCode = row.Text("material_code"), .MaterialName = row.Text("material_name"),
                .UnitCode = row.Text("unit_code"), .DecimalPlaces = row.Number("decimal_places"), .QtyPerBatch = row.Quantity("qty_per_batch"),
                .OnHand = row.Quantity("qty_on_hand"), .Available = row.Quantity("qty_available"), .EnoughFor = row.Quantity("can_make"),
                .IsLow = row.Number("is_low") = 1, .ExpiresInDays = row.NumberOrNothing("days_left")}))
        Await Task.WhenAll(productsTask, materialsTask).ConfigureAwait(False)

        Dim materials = materialsTask.Result.ToLookup(Function(m) m.Item1, Function(m) m.Item2)
        For Each product In productsTask.Result
            product.Materials.AddRange(materials(product.ProductId))
        Next
        Return productsTask.Result
    End Function
End Class
