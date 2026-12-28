Imports System.Globalization

''' <summary>How dates, times and quantities are written on screen (DESIGN.md section 7).</summary>
Public NotInheritable Class Display
    Public Const DateFormat As String = "d MMM yyyy"

    Private Sub New()
    End Sub

    ''' <summary>10.000 for kilos, 1,104 for pieces: the unit says how many decimals.</summary>
    Public Shared Function Quantity(value As Decimal, decimals As Integer) As String
        Return value.ToString("N" & decimals.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture)
    End Function

    ''' <summary>₱1,250.00</summary>
    Public Shared Function Money(value As Decimal) As String
        Return "₱" & value.ToString("N2", CultureInfo.InvariantCulture)
    End Function

    ''' <summary>Reads a number the user typed. Nothing if it is not a number.</summary>
    Public Shared Function ReadNumber(text As String) As Decimal?
        Dim value As Decimal
        If Decimal.TryParse(text.Trim(), NumberStyles.AllowThousands Or NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, value) Then Return value
        Return Nothing
    End Function

    ''' <summary>240, for a box where the user types.</summary>
    Public Shared Function Plain(value As Decimal) As String
        Return value.ToString("0.####", CultureInfo.InvariantCulture)
    End Function

    ''' <summary>1 batch, 5 batches, 1.25 batches</summary>
    Public Shared Function Batches(count As Decimal) As String
        Return count.ToString("#,0.##", CultureInfo.InvariantCulture) & If(count = 1, " batch", " batches")
    End Function

    ''' <summary>27 Dec 2026</summary>
    Public Shared Function DateOnly(value As Date) As String
        Return value.ToString(DateFormat, CultureInfo.InvariantCulture)
    End Function

    ''' <summary>For words that come after a comma.</summary>
    Public Shared Function LowerFirst(text As String) As String
        Return If(text = "", "", Char.ToLowerInvariant(text(0)) & text.Substring(1))
    End Function

    ''' <summary>3 days left, Expires today, Expired</summary>
    Public Shared Function DaysLeft(days As Integer) As String
        If days < 0 Then Return "Expired"
        If days = 0 Then Return "Expires today"
        Return If(days = 1, "1 day left", $"{days} days left")
    End Function

    ''' <summary>27 Dec 2026, 04:42</summary>
    Public Shared Function DateAndTime(value As Date) As String
        Return value.ToString(DateFormat & ", HH:mm", CultureInfo.InvariantCulture)
    End Function
End Class
