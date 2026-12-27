Imports System.Globalization

''' <summary>How dates, times and quantities are written on screen (DESIGN.md section 7).</summary>
Public NotInheritable Class Display
    Public Const DateFormat As String = "d MMM yyyy"

    Private Sub New()
    End Sub

    ''' <summary>27 Dec 2026, 04:42</summary>
    Public Shared Function DateAndTime(value As Date) As String
        Return value.ToString(DateFormat & ", HH:mm", CultureInfo.InvariantCulture)
    End Function
End Class
