Imports System.Collections.Generic
Imports System.Drawing
Imports System.Linq
Imports System.Threading.Tasks
Imports System.Windows.Forms

''' <summary>Four reports for any days, with a summary, and a file for Excel (R12).</summary>
Public Class ReportsPage
    Inherits AppPage

    Private ReadOnly _reports As ReportService
    Private ReadOnly _kinds As New FilterChips With {.Dock = DockStyle.Left, .AccessibleName = "Report"}
    Private ReadOnly _first As New AppDateBox With {.Dock = DockStyle.Left, .Width = 150, .AccessibleName = "From"}
    Private ReadOnly _last As New AppDateBox With {.Dock = DockStyle.Left, .Width = 150, .AccessibleName = "To"}
    Private ReadOnly _export As New AppButton With {.Text = "Export to Excel", .Icon = Icons.Export, .Kind = ButtonKind.Primary, .AutoSize = True, .Dock = DockStyle.Right, .Enabled = False}
    Private ReadOnly _grid As New AppGrid With {.Dock = DockStyle.Fill, .AccessibleName = "Report"}
    Private ReadOnly _summary As New FactStrip With {.Dock = DockStyle.Fill}
    Private _shown As ReportTable

    Public Sub New(reports As ReportService)
        _reports = reports
        Title = "Reports"
        SuspendLayout()
        Padding = New Padding(24, 20, 24, 20)
        _kinds.AddChip(NameOf(ReportKind.Production), "Production report")
        _kinds.AddChip(NameOf(ReportKind.Product), "Product report")
        _kinds.AddChip(NameOf(ReportKind.Order), "Order report")
        _kinds.AddChip(NameOf(ReportKind.Inventory), "Inventory report")
        _first.Value = Date.Today.AddDays(-6)
        _last.Value = Date.Today
        Dim top As New Panel With {.Dock = DockStyle.Top, .Height = 52, .Padding = New Padding(0, 0, 0, 16)}
        top.Controls.Add(_kinds)
        top.Controls.Add(_export)
        Dim days As New Panel With {.Dock = DockStyle.Top, .Height = 52, .Padding = New Padding(0, 0, 0, 16)}
        days.Controls.Add(_last)
        days.Controls.Add(WordBefore("To", 40))
        days.Controls.Add(_first)
        days.Controls.Add(WordBefore("From", 48))
        Dim holder As New Panel With {.Dock = DockStyle.Bottom, .Height = 96, .Padding = New Padding(0, 16, 0, 0)}
        Dim card As New AppPanel With {.Dock = DockStyle.Fill, .Padding = New Padding(20, 15, 20, 10)}
        card.Controls.Add(_summary)
        holder.Controls.Add(card)
        _grid.HideSelection()
        Controls.Add(_grid)
        Controls.Add(holder)
        Controls.Add(days)
        Controls.Add(top)
        ResumeLayout(True)

        AddHandler _kinds.ChosenChanged, Async Sub() Await NewReportAsync()
        AddHandler _first.DayChanged, Async Sub() Await NewReportAsync()
        AddHandler _last.DayChanged, Async Sub() Await NewReportAsync()
        AddHandler _export.Click, AddressOf OnExport
        AddHandler _grid.EmptyActionClick, Async Sub() Await RefreshAsync()
    End Sub

    Private Shared Function WordBefore(text As String, width As Integer) As Label
        Return New Label With {.Dock = DockStyle.Left, .Width = width, .Text = text, .ForeColor = Theme.Muted, .TextAlign = ContentAlignment.MiddleCenter}
    End Function

    Private Async Function NewReportAsync() As Task
        HasData = False
        Await RefreshAsync()
    End Function

    Protected Overrides Async Function LoadAsync() As Task
        Dim kind = DirectCast([Enum].Parse(GetType(ReportKind), _kinds.Chosen), ReportKind)
        Dim report = Await _reports.GetAsync(kind, _first.Value, _last.Value)
        If IsDisposed Then Return
        ShowReport(report)
    End Function

    Private Sub ShowReport(report As ReportTable)
        Dim isOther = _shown Is Nothing OrElse _shown.Kind <> report.Kind OrElse _grid.ColumnCount = 0
        _shown = report
        _grid.ForgetRows()
        If isOther Then
            _grid.DataSource = Nothing
            _grid.Columns.Clear()
            Dim cells = {NameOf(ReportRow.C0), NameOf(ReportRow.C1), NameOf(ReportRow.C2), NameOf(ReportRow.C3), NameOf(ReportRow.C4),
                NameOf(ReportRow.C5), NameOf(ReportRow.C6), NameOf(ReportRow.C7), NameOf(ReportRow.C8)}
            For i = 0 To report.Columns.Count - 1
                Dim column = report.Columns(i)
                If column.IsNumber Then
                    _grid.AddTextNumberColumn(cells(i), column.Header, column.Weight)
                Else
                    _grid.AddTextColumn(cells(i), column.Header, column.Weight)
                End If
            Next
        End If
        _grid.SetEmptyMessage("Nothing happened in these days.")
        _grid.SetRows(report.Rows, Function(r) r.Key, Function(r) "")
        _summary.SetFacts(report.Summary)
        _export.Enabled = report.Rows.Count > 0
    End Sub

    Protected Overrides Sub ShowLoadFailed(message As String)
        _grid.ForgetRows()
        _grid.SetRows(New List(Of ReportRow), Function(r) r.Key, Function(r) "")
        _summary.SetFacts()
        _export.Enabled = False
        _grid.SetEmptyMessage(message, "Try again")
    End Sub

    Private Async Sub OnExport(sender As Object, e As EventArgs)
        Dim report = _shown
        If report Is Nothing OrElse _export.Working Then Return
        Dim path As String
        Using dialog As New SaveFileDialog With {.Title = "Export to Excel", .Filter = "Excel table (*.csv)|*.csv", .DefaultExt = "csv",
                .FileName = $"{report.Title} {report.FirstDay:yyyy-MM-dd} to {report.LastDay:yyyy-MM-dd}.csv"}
            If dialog.ShowDialog(FindForm()) <> DialogResult.OK Then Return
            path = dialog.FileName
        End Using
        ' The app may have locked itself while the window was open
        If IsDisposed OrElse Not FindForm().Visible Then Return
        _export.Working = True
        Try
            Await ReportService.ExportAsync(report, path)
            If Not IsDisposed Then Toast.Show(Me, ToastKind.Success, $"{IO.Path.GetFileName(path)} saved")
        Catch ex As IO.IOException
            AppLog.WriteError("Export a report", ex)
            If Not IsDisposed Then Toast.Show(Me, ToastKind.Error, "The file could not be saved. If it is open in Excel, close it and try again.")
        Catch ex As Exception
            If Not IsDisposed Then AppErrors.Show(Me, ex, "Export a report")
        Finally
            If Not IsDisposed Then _export.Working = False
        End Try
    End Sub
End Class
