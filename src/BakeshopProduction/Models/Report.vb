Imports System.Collections.Generic

Public Enum ReportKind
    Production
    Product
    Order
    Inventory
End Enum

Public Class ReportColumn
    Public ReadOnly Property Header As String
    Public ReadOnly Property Weight As Single
    Public ReadOnly Property IsNumber As Boolean

    Public Sub New(header As String, weight As Single, Optional isNumber As Boolean = False)
        Me.Header = header
        Me.Weight = weight
        Me.IsNumber = isNumber
    End Sub
End Class

''' <summary>One line of a report. The table on screen reads the cells through C0 to C8.</summary>
Public Class ReportRow
    Private ReadOnly _cells As String()

    Public Sub New(ParamArray cells As String())
        _cells = cells
    End Sub

    Public Property Key As Integer

    Public ReadOnly Property Cells As IReadOnlyList(Of String)
        Get
            Return _cells
        End Get
    End Property

    Public ReadOnly Property C0 As String
        Get
            Return Cell(0)
        End Get
    End Property
    Public ReadOnly Property C1 As String
        Get
            Return Cell(1)
        End Get
    End Property
    Public ReadOnly Property C2 As String
        Get
            Return Cell(2)
        End Get
    End Property
    Public ReadOnly Property C3 As String
        Get
            Return Cell(3)
        End Get
    End Property
    Public ReadOnly Property C4 As String
        Get
            Return Cell(4)
        End Get
    End Property
    Public ReadOnly Property C5 As String
        Get
            Return Cell(5)
        End Get
    End Property
    Public ReadOnly Property C6 As String
        Get
            Return Cell(6)
        End Get
    End Property
    Public ReadOnly Property C7 As String
        Get
            Return Cell(7)
        End Get
    End Property
    Public ReadOnly Property C8 As String
        Get
            Return Cell(8)
        End Get
    End Property

    Private Function Cell(index As Integer) As String
        Return If(index < _cells.Length, _cells(index), "")
    End Function
End Class

''' <summary>A finished report: columns, lines and the summary under it.</summary>
Public Class ReportTable
    Public Property Kind As ReportKind
    Public Property Title As String = ""
    Public Property FirstDay As Date
    Public Property LastDay As Date
    Public Property ShopName As String = ""
    Public Property Columns As New List(Of ReportColumn)
    Public Property Rows As New List(Of ReportRow)
    ''' <summary>Word, number, word, number, and so on.</summary>
    Public Property Summary As String() = {}
End Class
