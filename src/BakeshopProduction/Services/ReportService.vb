Imports System.Collections.Generic
Imports System.IO
Imports System.Linq
Imports System.Text
Imports System.Threading.Tasks

''' <summary>Builds the four reports and saves them as a file for Excel.</summary>
Public Class ReportService
    Private ReadOnly _reports As ReportRepository
    Private ReadOnly _settings As SettingsRepository

    Public Sub New(reports As ReportRepository, settings As SettingsRepository)
        _reports = reports
        _settings = settings
    End Sub

    Public Async Function GetAsync(kind As ReportKind, firstDay As Date, lastDay As Date) As Task(Of ReportTable)
        If firstDay > lastDay Then Throw New BusinessException("The first day must be before the last day.", Nothing)
        Dim report As New ReportTable With {.Kind = kind, .FirstDay = firstDay, .LastDay = lastDay}
        report.ShopName = (Await _settings.GetCompanyAsync().ConfigureAwait(False)).ShopName
        Select Case kind
            Case ReportKind.Production : Await FillProductionsAsync(report).ConfigureAwait(False)
            Case ReportKind.Product : Await FillProductsAsync(report).ConfigureAwait(False)
            Case ReportKind.Order : Await FillOrdersAsync(report).ConfigureAwait(False)
            Case Else : Await FillInventoryAsync(report).ConfigureAwait(False)
        End Select
        For i = 0 To report.Rows.Count - 1
            report.Rows(i).Key = i + 1
        Next
        Return report
    End Function

    Private Async Function FillProductionsAsync(report As ReportTable) As Task
        Dim completed = Await _reports.CountCompletedOrdersAsync(report.FirstDay, report.LastDay).ConfigureAwait(False)
        Dim rows = Await _reports.GetProductionsAsync(report.FirstDay, report.LastDay).ConfigureAwait(False)
        report.Title = "Production report"
        report.Columns.AddRange({New ReportColumn("Date", 14), New ReportColumn("Production no.", 16), New ReportColumn("Product", 18), New ReportColumn("Type", 13),
            New ReportColumn("Order no.", 14), New ReportColumn("Planned", 10, True), New ReportColumn("Good", 10, True), New ReportColumn("Rejected", 10, True), New ReportColumn("Status", 13)})
        report.Rows.AddRange(rows.Select(Function(r) New ReportRow(Display.DateOnly(r.ScheduledDate), r.ProductionNo, r.ProductName, r.TypeName, r.OrderNo,
            Pieces(r.Planned), Pieces(r.Good), Pieces(r.Rejected), r.StatusName)))
        report.Summary = {"Total produced so far", Pieces(rows.Sum(Function(r) r.Good)), "Rejected", Pieces(rows.Sum(Function(r) r.Rejected)),
            "Orders completed", Pieces(completed), "Production records", Pieces(rows.Count)}
    End Function

    Private Async Function FillProductsAsync(report As ReportTable) As Task
        Dim rows = Await _reports.GetProductsAsync(report.FirstDay, report.LastDay).ConfigureAwait(False)
        report.Title = "Product report"
        report.Columns.AddRange({New ReportColumn("Product", 22), New ReportColumn("Price", 12, True), New ReportColumn("Good made", 12, True), New ReportColumn("Rejected", 11, True),
            New ReportColumn("Given to customers", 16, True), New ReportColumn("Written off", 12, True), New ReportColumn("On hand now", 13, True)})
        report.Rows.AddRange(rows.Select(Function(r) New ReportRow(r.Name, If(r.Price.HasValue, Display.Money(r.Price.Value), "Not set"), Pieces(r.Made), Pieces(r.Rejected),
            Pieces(r.Sold), Pieces(r.WrittenOff), Pieces(r.OnHand))))
        report.Summary = {"Good pieces made", Pieces(rows.Sum(Function(r) r.Made)), "Rejected", Pieces(rows.Sum(Function(r) r.Rejected)),
            "Given to customers", Pieces(rows.Sum(Function(r) r.Sold)), "Written off", Pieces(rows.Sum(Function(r) r.WrittenOff))}
    End Function

    Private Async Function FillOrdersAsync(report As ReportTable) As Task
        Dim rows = Await _reports.GetOrdersAsync(report.FirstDay, report.LastDay).ConfigureAwait(False)
        report.Title = "Order report"
        report.Columns.AddRange({New ReportColumn("Ordered", 13), New ReportColumn("Order no.", 13), New ReportColumn("Customer", 20), New ReportColumn("Product", 16),
            New ReportColumn("Quantity", 10, True), New ReportColumn("Total", 13, True), New ReportColumn("Due", 13), New ReportColumn("Status", 12)})
        report.Rows.AddRange(rows.Select(Function(r) New ReportRow(Display.DateOnly(r.OrderedAt), r.OrderNo, r.CustomerName, r.ProductName, Pieces(r.Quantity),
            Display.Money(r.Total), Display.DateOnly(r.DueDate), r.StatusName)))
        Dim completed = rows.Where(Function(r) r.StatusCode = "COMPLETED").ToList()
        report.Summary = {"Orders", Pieces(rows.Count), "Completed", Pieces(completed.Count), "Cancelled", Pieces(rows.Where(Function(r) r.StatusCode = "CANCELLED").Count()),
            "Total of completed orders", Display.Money(completed.Sum(Function(r) r.Total))}
    End Function

    Private Async Function FillInventoryAsync(report As ReportTable) As Task
        Dim rows = Await _reports.GetInventoryAsync(report.FirstDay, report.LastDay).ConfigureAwait(False)
        report.Title = "Inventory report"
        report.Columns.AddRange({New ReportColumn("Ingredient", 22), New ReportColumn("Unit", 7), New ReportColumn("Received", 12, True), New ReportColumn("Used in production", 15, True),
            New ReportColumn("Other out", 11, True), New ReportColumn("On hand now", 12, True), New ReportColumn("Available now", 13, True), New ReportColumn("Low at", 11, True), New ReportColumn("Status", 12)})
        report.Rows.AddRange(rows.Select(Function(r) New ReportRow(r.Name, r.UnitCode, Display.Quantity(r.Received, r.DecimalPlaces), Display.Quantity(r.Used, r.DecimalPlaces),
            Display.Quantity(r.OtherOut, r.DecimalPlaces), Display.Quantity(r.OnHand, r.DecimalPlaces), Display.Quantity(r.Available, r.DecimalPlaces),
            Display.Quantity(r.ReorderLevel, r.DecimalPlaces), If(r.Available <= 0, "Out of stock", If(r.IsLow, "Low stock", "Good")))))
        report.Summary = {"Ingredients", Pieces(rows.Count), "Good", Pieces(rows.Where(Function(r) r.Available > 0 AndAlso Not r.IsLow).Count()),
            "Low stock", Pieces(rows.Where(Function(r) r.Available > 0 AndAlso r.IsLow).Count()), "Out of stock", Pieces(rows.Where(Function(r) r.Available <= 0).Count())}
    End Function

    Private Shared Function Pieces(value As Decimal) As String
        Return Display.Quantity(value, 0)
    End Function

    ' ---------- File for Excel ----------

    ''' <summary>Saves the report as a CSV file, which Excel opens as a table.</summary>
    Public Shared Function ExportAsync(report As ReportTable, path As String) As Task
        Return Task.Run(Sub() File.WriteAllText(path, ToCsv(report), New UTF8Encoding(True)))
    End Function

    Public Shared Function ToCsv(report As ReportTable) As String
        Dim lines As New List(Of String) From {
            CsvLine({report.ShopName}), CsvLine({report.Title}),
            CsvLine({$"{Display.DateOnly(report.FirstDay)} to {Display.DateOnly(report.LastDay)}"}), "",
            CsvLine(report.Columns.Select(Function(c) c.Header))}
        For Each row In report.Rows
            lines.Add(CsvLine(row.Cells.Select(Function(cell, i) If(report.Columns(i).IsNumber, PlainNumber(cell), cell))))
        Next
        lines.Add("")
        For i = 0 To report.Summary.Length - 2 Step 2
            lines.Add(CsvLine({report.Summary(i), PlainNumber(report.Summary(i + 1))}))
        Next
        Return String.Join(Environment.NewLine, lines) & Environment.NewLine
    End Function

    ' 1,250.00 and not ₱1,250.00: Excel must be able to add them up
    Private Shared Function PlainNumber(text As String) As String
        Dim digits = text.Replace("₱", "").Replace(",", "")
        Return If(Display.ReadNumber(digits).HasValue, digits, text)
    End Function

    Private Shared Function CsvLine(cells As IEnumerable(Of String)) As String
        Return String.Join(",", cells.Select(AddressOf CsvCell))
    End Function

    ' Excel would run a text that starts like a formula, for example a customer name "=1+1"
    Private Shared Function CsvCell(text As String) As String
        Dim safe = If(text <> "" AndAlso "=+-@".IndexOf(text(0)) >= 0, "'" & text, text)
        Return """" & safe.Replace("""", """""") & """"
    End Function
End Class
