''' <summary>One row of v_production_orders.</summary>
Public Class ProductionOrder
    Public Property ProductionId As Integer
    Public Property ProductionNo As String = ""
    Public Property ProductName As String = ""
    Public Property PlannedQty As Decimal
    Public Property GoodQty As Decimal
    Public Property RejectedQty As Decimal
    Public Property StatusCode As String = ""
    Public Property StatusName As String = ""
    Public Property ScheduledDate As Date
    Public Property CreatedAt As Date?
    Public Property CreatedBy As String = ""
    Public Property StartedAt As Date?
    Public Property StartedBy As String = ""
    Public Property CompletedAt As Date?
    Public Property CompletedBy As String = ""
    Public Property CancelledAt As Date?
    Public Property CancelledBy As String = ""
    Public Property CancelReason As String = ""

    ' For the drawn columns of AppGrid
    Public ReadOnly Property Status As StatusValue
        Get
            Return New StatusValue(StatusCode, StatusName)
        End Get
    End Property

    Public ReadOnly Property Produced As ProgressValue
        Get
            Return New ProgressValue(GoodQty, PlannedQty)
        End Get
    End Property
End Class
