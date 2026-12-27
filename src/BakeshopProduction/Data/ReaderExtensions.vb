Imports System.Data.Common
Imports System.Runtime.CompilerServices

''' <summary>Reads columns by name, and turns NULL into something the models can hold.</summary>
Friend Module ReaderExtensions
    <Extension>
    Public Function Number(reader As DbDataReader, column As String) As Integer
        Return reader.GetInt32(reader.GetOrdinal(column))
    End Function

    <Extension>
    Public Function NumberOrNothing(reader As DbDataReader, column As String) As Integer?
        Dim i = reader.GetOrdinal(column)
        If reader.IsDBNull(i) Then Return Nothing
        Return reader.GetInt32(i)
    End Function

    <Extension>
    Public Function Quantity(reader As DbDataReader, column As String) As Decimal
        Return reader.GetDecimal(reader.GetOrdinal(column))
    End Function

    <Extension>
    Public Function Text(reader As DbDataReader, column As String) As String
        Dim i = reader.GetOrdinal(column)
        Return If(reader.IsDBNull(i), "", reader.GetString(i))
    End Function

    <Extension>
    Public Function Moment(reader As DbDataReader, column As String) As Date?
        Dim i = reader.GetOrdinal(column)
        If reader.IsDBNull(i) Then Return Nothing
        Return reader.GetDateTime(i)
    End Function
End Module
