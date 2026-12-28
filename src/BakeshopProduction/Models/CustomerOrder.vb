''' <summary>One row of v_customer_orders.</summary>
Public Class CustomerOrder
    Implements IProductCard

    Public Property OrderId As Integer
    Public Property OrderNo As String = ""
    Public Property CustomerName As String = ""
    Public Property ContactNo As String = ""
    Public Property ProductId As Integer
    Public Property ProductName As String = ""
    Public Property ImageFile As String = ""
    Public Property UnitCode As String = ""
    Public Property DecimalPlaces As Integer
    Public Property Quantity As Decimal
    Public Property UnitPrice As Decimal
    Public Property Total As Decimal
    Public Property DueDate As Date
    Public Property StatusCode As String = ""
    Public Property StatusName As String = ""
    Public Property Remarks As String = ""
    ''' <summary>Finished products that can be given out now, for all orders together.</summary>
    Public Property Available As Decimal
    ''' <summary>The newest production for this order that was not cancelled, or 0.</summary>
    Public Property ProductionId As Integer
    Public Property ProductionNo As String = ""
    Public Property ProductionStatusCode As String = ""
    Public Property ProductionStatusName As String = ""
    ''' <summary>Open, nothing is being made for it, and the stock is not enough.</summary>
    Public Property CanProduce As Boolean
    Public Property CreatedAt As Date?
    Public Property CreatedBy As String = ""
    Public Property ConfirmedAt As Date?
    Public Property ConfirmedBy As String = ""
    Public Property CompletedAt As Date?
    Public Property CompletedBy As String = ""
    Public Property CancelledAt As Date?
    Public Property CancelledBy As String = ""
    Public Property CancelReason As String = ""

    Public ReadOnly Property IsOpen As Boolean
        Get
            Return StatusCode = "PENDING" OrElse StatusCode = "CONFIRMED"
        End Get
    End Property

    ''' <summary>A production for this order is planned or in progress.</summary>
    Public ReadOnly Property IsBeingMade As Boolean
        Get
            Return ProductionStatusCode = "PLANNED" OrElse ProductionStatusCode = "IN_PROGRESS"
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

    Public ReadOnly Property QuantityText As String
        Get
            Return Display.Quantity(Quantity, DecimalPlaces)
        End Get
    End Property

    Public ReadOnly Property TotalText As String
        Get
            Return Display.Money(Total)
        End Get
    End Property

    Public ReadOnly Property DueText As String
        Get
            Return Display.DateOnly(DueDate)
        End Get
    End Property

    ' ---------- As a card in New production ----------

    Public ReadOnly Property CardTitle As String Implements IProductCard.CardTitle
        Get
            Return $"{QuantityText} {ProductName}"
        End Get
    End Property

    Public ReadOnly Property CardText As String Implements IProductCard.CardText
        Get
            Return $"{OrderNo}, {CustomerName}"
        End Get
    End Property

    Public ReadOnly Property CardPhoto As String Implements IProductCard.CardPhoto
        Get
            Return ImageFile
        End Get
    End Property

    Public Overrides Function ToString() As String
        Return $"{CardTitle}, {CardText}"
    End Function
End Class
