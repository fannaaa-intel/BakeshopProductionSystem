Imports System.Collections.Generic
Imports System.Text.Json.Serialization

''' <summary>Everything the dashboard shows, read at one moment.</summary>
Public Class DashboardData
    ''' <summary>The time on the database server.</summary>
    Public Property AsOf As Date
    Public Property HasProductions As Boolean
    Public Property Figures As New DashboardFigures
    Public Property Bakes As New List(Of DashboardBake)
    Public Property NextBakes As New List(Of DashboardBake)
    Public Property Days As New List(Of DashboardDay)
    Public Property Materials As New List(Of DashboardMaterial)
    ''' <summary>The newest productions, whatever their status.</summary>
    Public Property Recent As New List(Of DashboardBake)
    ' For the side menu and the messages, not for the web page
    <JsonIgnore> Public Property ShopName As String = ""
    <JsonIgnore> Public Property InProgress As Integer
    ''' <summary>Expired or expiring soon.</summary>
    <JsonIgnore> Public Property LotsToWatch As Integer
    ''' <summary>Productions completed in the last day.</summary>
    <JsonIgnore> Public Property Completed As New List(Of CompletedProduction)
End Class

Public Class DashboardFigures
    Public Property GoodToday As Decimal
    Public Property RejectedToday As Decimal
    ''' <summary>Orders that nobody confirmed yet.</summary>
    Public Property PendingOrders As Integer
    ''' <summary>The earliest due date of a pending order.</summary>
    Public Property NextDue As Date?
    ''' <summary>Raw materials that are low or out of stock.</summary>
    Public Property LowItems As Integer
    Public Property OutItems As Integer
    ''' <summary>The total of the orders completed today.</summary>
    Public Property RevenueToday As Decimal
    Public Property OrdersToday As Integer
End Class

Public Class DashboardBake
    Public Property ProductionId As Integer
    Public Property ProductionNo As String = ""
    Public Property ProductName As String = ""
    Public Property ImageFile As String = ""
    Public Property Planned As Decimal
    Public Property Good As Decimal
    Public Property Rejected As Decimal
    Public Property StatusCode As String = ""
    Public Property StatusName As String = ""
    Public Property ScheduledDate As Date
    Public Property StartedAt As Date?
    Public Property CountedAt As Date?
    Public Property CompletedAt As Date?
    ''' <summary>Planned or Order-based.</summary>
    Public Property TypeName As String = ""

    Public ReadOnly Property IsReady As Boolean
        Get
            Return StatusCode = "IN_PROGRESS" AndAlso Good + Rejected >= Planned
        End Get
    End Property
End Class

Public Class DashboardDay
    Public Property Day As Date
    ''' <summary>Good pieces of planned production.</summary>
    Public Property Planned As Decimal
    ''' <summary>Good pieces made for customer orders.</summary>
    Public Property ForOrders As Decimal
    Public Property Rejected As Decimal
End Class

''' <summary>A lot that is expired or expiring soon, or a material that is low.</summary>
Public Class DashboardMaterial
    ''' <summary>0 when the whole material is low, not one lot.</summary>
    Public Property LotId As Integer
    Public Property ItemId As Integer
    Public Property ItemName As String = ""
    ''' <summary>EXPIRED, LOW or EXPIRING_SOON.</summary>
    Public Property StateCode As String = ""
    Public Property State As String = ""
    Public Property Detail As String = ""
End Class

Public Class CompletedProduction
    Public Property ProductionId As Integer
    Public Property ProductionNo As String = ""
    Public Property UserId As Integer
End Class
