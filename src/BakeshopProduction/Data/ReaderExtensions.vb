Imports System.Data.Common
Imports System.Globalization
Imports System.Runtime.CompilerServices
Imports MySqlConnector

''' <summary>Reads columns by name, and turns NULL into something the models can hold.</summary>
Friend Module ReaderExtensions
    <Extension>
    Public Function Number(reader As DbDataReader, column As String) As Integer
        ' Convert, because MySQL sends yes/no columns, counts and small numbers as different types
        Return Convert.ToInt32(reader.GetValue(reader.GetOrdinal(column)), CultureInfo.InvariantCulture)
    End Function

    <Extension>
    Public Function NumberOrNothing(reader As DbDataReader, column As String) As Integer?
        Dim i = reader.GetOrdinal(column)
        If reader.IsDBNull(i) Then Return Nothing
        Return Number(reader, column)
    End Function

    <Extension>
    Public Function Quantity(reader As DbDataReader, column As String) As Decimal
        Return reader.GetDecimal(reader.GetOrdinal(column))
    End Function

    <Extension>
    Public Function QuantityOrNothing(reader As DbDataReader, column As String) As Decimal?
        Dim i = reader.GetOrdinal(column)
        If reader.IsDBNull(i) Then Return Nothing
        Return reader.GetDecimal(i)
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

    ''' <summary>Sends a day, or NULL for any day.</summary>
    <Extension>
    Public Sub AddDay(parameters As MySqlParameterCollection, name As String, day As Date?)
        parameters.AddWithValue(name, If(day.HasValue, CObj(day.Value.Date), DBNull.Value))
    End Sub
End Module
