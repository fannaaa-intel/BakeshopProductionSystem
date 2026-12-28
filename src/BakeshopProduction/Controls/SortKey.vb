Imports System.Globalization
Imports System.Text.RegularExpressions

''' <summary>What a table compares when it sorts. The tables show finished words, so 9 pc must come before 10 pc, and 2 Jan after 30 Dec:
''' numbers and dates are read back from the words. Numbers come first, then dates, then other words.</summary>
Friend Structure SortKey
    Implements IComparable(Of SortKey)

    ' 240, 1,104, -10.400, ₱1,250.00, and any of them with a unit behind it: 0.990 L
    Private Shared ReadOnly NumberWithUnit As New Regex("^([+-]?)₱?(\d[\d,]*(?:\.\d+)?)(?: [^\s\d]+)?$", RegexOptions.CultureInvariant)
    Private Shared ReadOnly DateFormats As String() = {Display.DateFormat, Display.DateFormat & ", HH:mm"}

    Private ReadOnly _kind As Integer
    Private ReadOnly _number As Decimal
    Private ReadOnly _words As String

    Private Sub New(kind As Integer, number As Decimal, words As String)
        _kind = kind
        _number = number
        _words = words
    End Sub

    Public ReadOnly Property IsEmpty As Boolean
        Get
            Return _kind = 3
        End Get
    End Property

    Public Shared Function [Of](value As Object) As SortKey
        If value Is Nothing Then Return New SortKey(3, 0D, "")
        If TypeOf value Is ProgressValue Then Return New SortKey(0, DirectCast(value, ProgressValue).Done, "")
        If TypeOf value Is SignedValue Then Return New SortKey(0, DirectCast(value, SignedValue).Value, "")
        If TypeOf value Is Date Then Return New SortKey(1, DirectCast(value, Date).Ticks, "")
        If TypeOf value Is Integer OrElse TypeOf value Is Long OrElse TypeOf value Is Decimal Then Return New SortKey(0, Convert.ToDecimal(value, CultureInfo.InvariantCulture), "")
        Return FromWords(value.ToString())
    End Function

    Private Shared Function FromWords(words As String) As SortKey
        If String.IsNullOrWhiteSpace(words) Then Return New SortKey(3, 0D, "")
        Dim day As Date
        If Date.TryParseExact(words, DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, day) Then Return New SortKey(1, day.Ticks, "")
        Dim found = NumberWithUnit.Match(words)
        Dim number As Decimal
        If found.Success AndAlso Decimal.TryParse(found.Groups(1).Value & found.Groups(2).Value, NumberStyles.Number, CultureInfo.InvariantCulture, number) Then Return New SortKey(0, number, "")
        Return New SortKey(2, 0D, words)
    End Function

    Public Function CompareTo(other As SortKey) As Integer Implements IComparable(Of SortKey).CompareTo
        If _kind <> other._kind Then Return _kind.CompareTo(other._kind)
        If _kind = 2 Then Return String.Compare(_words, other._words, StringComparison.CurrentCultureIgnoreCase)
        Return _number.CompareTo(other._number)
    End Function
End Structure
