Imports System.Collections.Generic
Imports System.Linq
Imports System.Threading.Tasks

''' <summary>Puts together what the dashboard and the side menu show.</summary>
Public Class DashboardService
    Private Const ChartDays As Integer = 7
    Private Const NextLimit As Integer = 3
    Private Const RecentLimit As Integer = 8

    Private ReadOnly _repository As DashboardRepository

    Public Sub New(repository As DashboardRepository)
        _repository = repository
    End Sub

    Public Async Function GetAsync() As Task(Of DashboardData)
        ' All at once: each call has its own connection
        Dim figures = _repository.GetFiguresAsync()
        Dim bakes = _repository.GetTodaysBakesAsync()
        Dim nextBakes = _repository.GetNextBakesAsync(NextLimit)
        Dim days = _repository.GetDaysAsync(ChartDays)
        Dim low = _repository.GetLowMaterialsAsync()
        Dim lots = _repository.GetMaterialLotsToWatchAsync()
        Dim recent = _repository.GetRecentAsync(RecentLimit)
        Dim completed = _repository.GetCompletedAsync()
        Await Task.WhenAll(figures, bakes, nextBakes, days, low, lots, recent, completed).ConfigureAwait(False)

        Dim data = figures.Result
        data.Bakes = bakes.Result
        data.NextBakes = nextBakes.Result
        data.Days = FillDays(days.Result, data.AsOf.Date)
        data.Materials = MaterialsToWatch(lots.Result, low.Result)
        data.Recent = recent.Result
        data.Completed = completed.Result
        Return data
    End Function

    ''' <summary>The last days with today at the end. A day without counts gets zeros.</summary>
    Private Shared Function FillDays(found As IEnumerable(Of DashboardDay), today As Date) As List(Of DashboardDay)
        Dim byDay = found.ToDictionary(Function(d) d.Day.Date)
        Dim all As New List(Of DashboardDay)
        For i = ChartDays - 1 To 0 Step -1
            Dim day = today.AddDays(-i)
            Dim counted As DashboardDay = Nothing
            all.Add(If(byDay.TryGetValue(day, counted), counted, New DashboardDay With {.Day = day}))
        Next
        Return all
    End Function

    ''' <summary>Expired first, then low, then expiring soon.</summary>
    Private Shared Function MaterialsToWatch(lots As List(Of LotRow), low As List(Of LowMaterialRow)) As List(Of DashboardMaterial)
        Dim expired = lots.Where(Function(l) l.StateCode = "EXPIRED").Select(AddressOf FromLot)
        Dim soon = lots.Where(Function(l) l.StateCode <> "EXPIRED").Select(AddressOf FromLot)
        Dim lowItems = low.Select(Function(m) New DashboardMaterial With {
            .ItemId = m.ItemId, .ItemName = m.ItemName, .StateCode = "LOW",
            .State = If(m.Available <= 0, "None left", "Low"),
            .Detail = $"{Display.Quantity(m.Available, m.DecimalPlaces)} {m.UnitCode} available, reorder at {Display.Quantity(m.ReorderLevel, m.DecimalPlaces)}"})
        Return expired.Concat(lowItems).Concat(soon).ToList()
    End Function

    Private Shared Function FromLot(lot As LotRow) As DashboardMaterial
        Return New DashboardMaterial With {
            .LotId = lot.LotId, .ItemId = lot.ItemId, .ItemName = lot.ItemName, .StateCode = lot.StateCode,
            .State = Display.DaysLeft(lot.DaysLeft),
            .Detail = $"{Display.Quantity(lot.OnHand, lot.DecimalPlaces)} {lot.UnitCode}, {lot.LotNo}"}
    End Function
End Class
