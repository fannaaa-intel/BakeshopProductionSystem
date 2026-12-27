Imports System.Collections.Generic
Imports System.Linq
Imports System.Threading.Tasks

''' <summary>Puts together what the dashboard and the side menu show.</summary>
Public Class DashboardService
    Private Const ChartDays As Integer = 7
    Private Const NextLimit As Integer = 3
    Private Const ActivityLimit As Integer = 20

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
        Dim activity = _repository.GetActivityAsync(ActivityLimit)
        Await Task.WhenAll(figures, bakes, nextBakes, days, low, lots, activity).ConfigureAwait(False)

        Dim data = figures.Result
        data.Bakes = bakes.Result
        data.NextBakes = nextBakes.Result
        data.Days = FillDays(days.Result, data.AsOf.Date)
        data.Materials = MaterialsToWatch(lots.Result, low.Result)
        data.Activity = activity.Result.Select(AddressOf Describe).ToList()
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

    Private Shared Function Describe(row As ActivityRow) As DashboardActivity
        Dim quantity = Display.Quantity(row.Quantity, row.DecimalPlaces)
        Dim what As String
        Select Case row.Kind
            Case "PLANNED" : what = $"planned {quantity} {row.ItemName}"
            Case "IN_PROGRESS" : what = $"started {quantity} {row.ItemName}"
            Case "COMPLETED" : what = $"completed {quantity} {row.ItemName}"
            Case "CANCELLED" : what = $"cancelled {quantity} {row.ItemName}"
            Case "COUNTED"
                Dim rejected = Display.Quantity(row.Rejected, row.DecimalPlaces)
                If row.Quantity = 0 Then
                    what = $"rejected {rejected} {row.ItemName}"
                Else
                    what = $"counted {quantity} {row.ItemName}" & If(row.Rejected > 0, $", {rejected} rejected", "")
                End If
            Case Else : what = $"wrote off {quantity} {row.UnitCode} {row.ItemName}"
        End Select
        Return New DashboardActivity With {
            .Key = $"{row.Source}-{row.SourceId}", .HappenedAt = row.HappenedAt, .Kind = row.Kind, .Text = $"{row.UserName} {what}",
            .Reference = row.Reference, .ProductionId = row.ProductionId, .LotId = row.LotId, .ItemName = row.ItemName, .UserId = row.UserId}
    End Function
End Class
