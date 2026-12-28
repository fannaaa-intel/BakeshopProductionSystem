Imports System.Collections.Generic

''' <summary>One row of v_production_orders.</summary>
Public Class ProductionOrder
    Public Property ProductionId As Integer
    Public Property ProductionNo As String = ""
    Public Property ProductId As Integer
    Public Property ProductName As String = ""
    Public Property ImageFile As String = ""
    Public Property PlannedQty As Decimal
    Public Property PlannedBatches As Decimal
    Public Property GoodQty As Decimal
    Public Property RejectedQty As Decimal
    Public Property StatusCode As String = ""
    Public Property StatusName As String = ""
    Public Property ScheduledDate As Date
    Public Property Remarks As String = ""
    Public Property CreatedAt As Date?
    Public Property CreatedBy As String = ""
    Public Property StartedAt As Date?
    Public Property StartedBy As String = ""
    Public Property CompletedAt As Date?
    Public Property CompletedBy As String = ""
    Public Property CancelledAt As Date?
    Public Property CancelledBy As String = ""
    Public Property CancelReason As String = ""
    ''' <summary>The customer order it is made for, or 0 for planned production.</summary>
    Public Property OrderId As Integer
    Public Property OrderNo As String = ""
    Public Property CustomerName As String = ""
    Public Property DueDate As Date?
    ''' <summary>Planned or Order-based.</summary>
    Public Property TypeName As String = ""

    ''' <summary>Good pieces that may still be recorded.</summary>
    Public ReadOnly Property StillToMake As Decimal
        Get
            Return Math.Max(PlannedQty - GoodQty, 0)
        End Get
    End Property

    ' ---------- As shown in the list ----------

    Public ReadOnly Property Product As ProductValue
        Get
            Return New ProductValue(ProductName, ImageFile)
        End Get
    End Property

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

    Public ReadOnly Property PlannedText As String
        Get
            Return Display.Quantity(PlannedQty, 0)
        End Get
    End Property

    Public ReadOnly Property ScheduledText As String
        Get
            Return Display.DateOnly(ScheduledDate)
        End Get
    End Property
End Class

''' <summary>Pieces recorded at one moment.</summary>
Public Class ProductionOutput
    Public Property GoodQty As Decimal
    Public Property RejectedQty As Decimal
    Public Property RecordedAt As Date
    Public Property RecordedBy As String = ""
End Class

''' <summary>What to look for in the list. Empty texts and days mean everything.</summary>
Public Class ProductionFilter
    Public Property StatusCode As String = ""
    ''' <summary>PLANNED or ORDER.</summary>
    Public Property TypeCode As String = ""
    Public Property FirstDay As Date?
    Public Property LastDay As Date?
    Public Property Search As String = ""

    Public ReadOnly Property IsEmpty As Boolean
        Get
            Return StatusCode = "" AndAlso TypeCode = "" AndAlso Search = "" AndAlso Not FirstDay.HasValue AndAlso Not LastDay.HasValue
        End Get
    End Property
End Class

''' <summary>The rows that match a filter and a search, and how many there are of each status.</summary>
Public Class ProductionList
    Public Property Rows As New List(Of ProductionOrder)
    ''' <summary>By status code, for the same search.</summary>
    Public Property Counts As New Dictionary(Of String, Integer)
End Class

''' <summary>One material for a new production: what is needed, and what is available.</summary>
Public Class MaterialCheck
    Public Property MaterialId As Integer
    Public Property MaterialName As String = ""
    Public Property UnitCode As String = ""
    Public Property DecimalPlaces As Integer
    Public Property QtyPerBatch As Decimal
    Public Property Needed As Decimal
    Public Property Available As Decimal
    Public Property ShortQty As Decimal
    ''' <summary>Batches for the whole production. The same on every row.</summary>
    Public Property Batches As Decimal
    ''' <summary>Pieces this material is enough for.</summary>
    Public Property EnoughFor As Decimal

    Public ReadOnly Property PerBatchText As String
        Get
            Return Display.Quantity(QtyPerBatch, DecimalPlaces)
        End Get
    End Property

    Public ReadOnly Property NeededText As String
        Get
            Return Display.Quantity(Needed, DecimalPlaces)
        End Get
    End Property

    Public ReadOnly Property AvailableText As String
        Get
            Return Display.Quantity(Available, DecimalPlaces)
        End Get
    End Property

    Public ReadOnly Property Check As StatusValue
        Get
            Return If(ShortQty > 0, New StatusValue("LOW", "Short " & Display.Quantity(ShortQty, DecimalPlaces)), New StatusValue("COMPLETED", "Enough"))
        End Get
    End Property
End Class
