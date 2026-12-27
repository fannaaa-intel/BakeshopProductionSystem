Imports System.Collections.Generic

''' <summary>What completing a production will do to the stock. Read just before, changed only by the stored procedure.</summary>
Public Class CompletionPreview
    Public Property Materials As New List(Of MaterialUse)
    ''' <summary>The finished product: on hand now, and after completing.</summary>
    Public Property ProductOnHand As Decimal
    Public Property ProductAfter As Decimal
End Class

''' <summary>One material that completing a production takes out of stock.</summary>
Public Class MaterialUse
    Public Property MaterialId As Integer
    Public Property MaterialName As String = ""
    Public Property UnitCode As String = ""
    Public Property DecimalPlaces As Integer
    Public Property OnHand As Decimal
    Public Property Used As Decimal
    Public Property After As Decimal

    Public ReadOnly Property OnHandText As String
        Get
            Return Display.Quantity(OnHand, DecimalPlaces)
        End Get
    End Property

    Public ReadOnly Property Deduct As SignedValue
        Get
            Return New SignedValue(-Used, DecimalPlaces, "")
        End Get
    End Property

    Public ReadOnly Property AfterText As String
        Get
            Return Display.Quantity(After, DecimalPlaces)
        End Get
    End Property
End Class

''' <summary>One row of v_stock_movements.</summary>
Public Class StockMovement
    Public Property MovementId As Integer
    Public Property MovedAt As Date
    Public Property ItemName As String = ""
    Public Property ImageFile As String = ""
    Public Property UnitCode As String = ""
    Public Property DecimalPlaces As Integer
    Public Property LotNo As String = ""
    Public Property ExpiryDate As Date?
    Public Property TypeName As String = ""
    Public Property SignedQty As Decimal
    Public Property ProductionNo As String = ""
    Public Property MovedBy As String = ""
    Public Property Remarks As String = ""

    Public ReadOnly Property MovedAtText As String
        Get
            Return Display.DateAndTime(MovedAt)
        End Get
    End Property

    Public ReadOnly Property Item As ProductValue
        Get
            Return New ProductValue(ItemName, ImageFile)
        End Get
    End Property

    Public ReadOnly Property Quantity As SignedValue
        Get
            Return New SignedValue(SignedQty, DecimalPlaces, UnitCode)
        End Get
    End Property

    Public ReadOnly Property ExpiryText As String
        Get
            Return If(ExpiryDate.HasValue, Display.DateOnly(ExpiryDate.Value), "")
        End Get
    End Property

    ''' <summary>The production, or why the stock was changed.</summary>
    Public ReadOnly Property Reason As String
        Get
            Return If(ProductionNo <> "", ProductionNo, Remarks)
        End Get
    End Property
End Class

''' <summary>The newest movements that match, and how many match in all.</summary>
Public Class MovementList
    Public Property Rows As New List(Of StockMovement)
    Public Property Total As Integer
End Class

''' <summary>One row of v_stock_lots, with the totals of its item.</summary>
Public Class StockLot
    Public Property LotId As Integer
    Public Property LotNo As String = ""
    Public Property ItemId As Integer
    Public Property ItemCode As String = ""
    Public Property ItemName As String = ""
    Public Property ImageFile As String = ""
    Public Property UnitCode As String = ""
    Public Property DecimalPlaces As Integer
    Public Property OnHand As Decimal
    Public Property ReceivedDate As Date
    Public Property ExpiryDate As Date?
    Public Property DaysLeft As Integer?
    Public Property StateCode As String = ""
    Public Property ItemOnHand As Decimal
    Public Property ItemSetAside As Decimal
    Public Property ItemAvailable As Decimal
    Public Property IsLow As Boolean

    Public ReadOnly Property Item As ProductValue
        Get
            Return New ProductValue(ItemName, ImageFile)
        End Get
    End Property

    Public ReadOnly Property OnHandText As String
        Get
            Return $"{Display.Quantity(OnHand, DecimalPlaces)} {UnitCode}"
        End Get
    End Property

    Public ReadOnly Property ReceivedText As String
        Get
            Return Display.DateOnly(ReceivedDate)
        End Get
    End Property

    Public ReadOnly Property ExpiryText As String
        Get
            Return If(ExpiryDate.HasValue, Display.DateOnly(ExpiryDate.Value), "Does not expire")
        End Get
    End Property

    Public ReadOnly Property State As StatusValue
        Get
            Return New StatusValue(StateCode, If(DaysLeft.HasValue, Display.DaysLeft(DaysLeft.Value), ""))
        End Get
    End Property
End Class
