Imports System.Collections.Generic
Imports System.Linq

''' <summary>A finished product with its recipe in use. Without a recipe, Materials is empty.</summary>
Public Class ProductRecipe
    Implements IProductCard

    Public Property ProductId As Integer
    Public Property ProductCode As String = ""
    Public Property ProductName As String = ""
    Public Property ImageFile As String = ""
    Public Property VersionNo As Integer
    ''' <summary>Pieces in one batch. 0 if there is no recipe.</summary>
    Public Property BatchSize As Decimal
    Public Property Materials As New List(Of RecipeMaterial)

    ''' <summary>The most pieces the available stock is enough for.</summary>
    Public ReadOnly Property CanMake As Decimal
        Get
            Return If(Materials.Count = 0, 0D, Materials.Min(Function(m) m.EnoughFor))
        End Get
    End Property

    ''' <summary>The material that is used up first.</summary>
    Public ReadOnly Property RunsOutFirst As RecipeMaterial
        Get
            Return Materials.OrderBy(Function(m) m.EnoughFor).FirstOrDefault()
        End Get
    End Property

    Public ReadOnly Property CardTitle As String Implements IProductCard.CardTitle
        Get
            Return ProductName
        End Get
    End Property

    Public ReadOnly Property CardText As String Implements IProductCard.CardText
        Get
            Return ProductCode
        End Get
    End Property

    Public ReadOnly Property CardPhoto As String Implements IProductCard.CardPhoto
        Get
            Return ImageFile
        End Get
    End Property

    ' What a screen reader says for a line in the list
    Public Overrides Function ToString() As String
        Return $"{ProductName}, {ProductCode}"
    End Function
End Class

''' <summary>One material of a recipe, with its stock now.</summary>
Public Class RecipeMaterial
    Public Property MaterialId As Integer
    Public Property MaterialCode As String = ""
    Public Property MaterialName As String = ""
    Public Property UnitCode As String = ""
    Public Property DecimalPlaces As Integer
    Public Property QtyPerBatch As Decimal
    Public Property OnHand As Decimal
    Public Property Available As Decimal
    Public Property EnoughFor As Decimal
    Public Property IsLow As Boolean
    ''' <summary>Days until the next lot expires, if that is soon.</summary>
    Public Property ExpiresInDays As Integer?

    ' ---------- As shown in the table ----------

    Public ReadOnly Property PerBatchText As String
        Get
            Return Display.Quantity(QtyPerBatch, DecimalPlaces)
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

    Public ReadOnly Property EnoughForText As String
        Get
            Return Display.Quantity(EnoughFor, 0) & " pc"
        End Get
    End Property

    Public ReadOnly Property Watch As StatusValue
        Get
            Dim expiry = If(ExpiresInDays.HasValue, Display.DaysLeft(ExpiresInDays.Value), "")
            If Available <= 0 Then Return New StatusValue("LOW", "None left")
            If IsLow Then Return New StatusValue("LOW", If(expiry = "", "Low", "Low, " & Display.LowerFirst(expiry)))
            Return New StatusValue(If(expiry = "", "", "EXPIRING_SOON"), expiry)
        End Get
    End Property
End Class
