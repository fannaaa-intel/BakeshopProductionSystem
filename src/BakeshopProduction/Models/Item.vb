''' <summary>An ingredient or a finished product, with its stock now (v_item_stock).</summary>
Public Class Item
    Public Property ItemId As Integer
    Public Property Code As String = ""
    Public Property Name As String = ""
    Public Property ImageFile As String = ""
    ''' <summary>A finished product. Otherwise it is an ingredient.</summary>
    Public Property IsProduct As Boolean
    Public Property UnitId As Integer
    Public Property UnitCode As String = ""
    Public Property DecimalPlaces As Integer
    Public Property OnHand As Decimal
    Public Property Expired As Decimal
    Public Property SetAside As Decimal
    Public Property Available As Decimal
    Public Property ReorderLevel As Decimal
    Public Property IsLow As Boolean
    Public Property ShelfLifeDays As Integer?
    ''' <summary>Nothing until an administrator sets it. Only for finished products.</summary>
    Public Property Price As Decimal?
    Public Property IsActive As Boolean
    Public Property HasRecipe As Boolean

    ''' <summary>GOOD, LOW, OUT or NOT_IN_USE.</summary>
    Public ReadOnly Property StockCode As String
        Get
            If Not IsActive Then Return "NOT_IN_USE"
            If Available <= 0 Then Return "OUT"
            Return If(IsLow, "LOW", "GOOD")
        End Get
    End Property

    ' ---------- As shown in the list ----------

    Public ReadOnly Property Item As ProductValue
        Get
            Return New ProductValue(Name, ImageFile)
        End Get
    End Property

    Public ReadOnly Property StockStatus As StatusValue
        Get
            Select Case StockCode
                Case "OUT" : Return New StatusValue("CANCELLED", "Out of stock")
                Case "LOW" : Return New StatusValue("EXPIRING_SOON", "Low stock")
                Case "GOOD" : Return New StatusValue("COMPLETED", "Good")
                Case Else : Return New StatusValue("PLANNED", "Not in use")
            End Select
        End Get
    End Property

    Public ReadOnly Property UseStatus As StatusValue
        Get
            Return If(IsActive, New StatusValue("COMPLETED", "Active"), New StatusValue("PLANNED", "Not in use"))
        End Get
    End Property

    Public ReadOnly Property KindText As String
        Get
            Return If(IsProduct, "Product", "Ingredient")
        End Get
    End Property

    Public ReadOnly Property OnHandText As String
        Get
            Return Display.Quantity(OnHand, DecimalPlaces)
        End Get
    End Property

    Public ReadOnly Property AvailableText As String
        Get
            Return Display.Quantity(Available, DecimalPlaces)
        End Get
    End Property

    Public ReadOnly Property ReorderText As String
        Get
            Return Display.Quantity(ReorderLevel, DecimalPlaces)
        End Get
    End Property

    Public ReadOnly Property PriceText As String
        Get
            Return If(Price.HasValue, Display.Money(Price.Value), "Not set")
        End Get
    End Property

    ' In the list of products for a new order
    Public Overrides Function ToString() As String
        Return $"{Name}, {PriceText}"
    End Function
End Class

''' <summary>What the add and edit windows send. ItemId 0 means a new item.</summary>
Public Class ItemInput
    Public Property ItemId As Integer
    Public Property IsProduct As Boolean
    Public Property Name As String = ""
    Public Property UnitId As Integer
    Public Property ReorderLevel As Decimal
    Public Property ShelfLifeDays As Integer?
    Public Property Price As Decimal?
End Class

''' <summary>One line in a pick list, for example a unit or a role.</summary>
Public Class Choice
    Public ReadOnly Property Id As Integer
    Public ReadOnly Property Name As String

    Public Sub New(id As Integer, name As String)
        Me.Id = id
        Me.Name = name
    End Sub

    Public Overrides Function ToString() As String
        Return Name
    End Function
End Class
