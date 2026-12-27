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
    Public Property Activity As New List(Of DashboardActivity)
    ''' <summary>Expired or expiring soon, for the side menu.</summary>
    <JsonIgnore> Public Property LotsToWatch As Integer
End Class

Public Class DashboardFigures
    Public Property Planned As Integer
    ''' <summary>Planned for a day that is over, but never started.</summary>
    Public Property Late As Integer
    Public Property NextDate As Date?
    Public Property InProgress As Integer
    ''' <summary>In progress, and every planned piece is counted.</summary>
    Public Property Ready As Integer
    Public Property GoodToday As Decimal
    Public Property RejectedToday As Decimal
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

    Public ReadOnly Property IsReady As Boolean
        Get
            Return StatusCode = "IN_PROGRESS" AndAlso Good + Rejected >= Planned
        End Get
    End Property
End Class

Public Class DashboardDay
    Public Property Day As Date
    Public Property Good As Decimal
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

Public Class DashboardActivity
    Public Property Key As String = ""
    Public Property HappenedAt As Date
    ''' <summary>PLANNED, IN_PROGRESS, COUNTED, COMPLETED, CANCELLED or WRITTEN_OFF.</summary>
    Public Property Kind As String = ""
    Public Property Text As String = ""
    Public Property Reference As String = ""
    Public Property ProductionId As Integer
    Public Property LotId As Integer
    Public Property ItemName As String = ""
    <JsonIgnore> Public Property UserId As Integer
End Class
