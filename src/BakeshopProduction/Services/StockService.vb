Imports System.Collections.Generic
Imports System.Threading.Tasks

''' <summary>Stock movements and lots. Changes go through the stored procedures.</summary>
Public Class StockService
    Private ReadOnly _stock As StockRepository
    Private ReadOnly _user As UserAccount

    Public Sub New(stock As StockRepository, user As UserAccount)
        _stock = stock
        _user = user
    End Sub

    Public Function GetMovementsAsync(filter As String, itemId As Integer, search As String, firstDay As Date?) As Task(Of MovementList)
        Return _stock.GetMovementsAsync(filter, itemId, search, firstDay)
    End Function

    Public Function GetLotsAsync() As Task(Of List(Of StockLot))
        Return _stock.GetLotsAsync()
    End Function

    ''' <summary>Stock that came in, bought or baked before: always a new lot.</summary>
    Public Async Function ReceiveAsync(item As Item, quantity As Decimal, expiry As Date?, remarks As String) As Task
        _user.CheckCanEdit()
        Await _stock.ReceiveAsync(item.ItemId, item.IsProduct, quantity, expiry, remarks, _user.UserId).ConfigureAwait(False)
    End Function

    Public Async Function TakeOutAsync(itemId As Integer, quantity As Decimal, reason As String) As Task
        _user.CheckCanEdit()
        Await _stock.TakeOutAsync(itemId, quantity, reason, _user.UserId).ConfigureAwait(False)
    End Function

    ''' <summary>"seen" is the stock that was on the screen while counting.</summary>
    Public Async Function CorrectCountAsync(itemId As Integer, seen As Decimal, counted As Decimal, reason As String) As Task
        _user.CheckCanEdit()
        Await _stock.CorrectCountAsync(itemId, seen, counted, reason, _user.UserId).ConfigureAwait(False)
    End Function

    Public Async Function WriteOffAsync(lotId As Integer, quantity As Decimal, reason As String) As Task
        _user.CheckCanEdit()
        Await _stock.WriteOffAsync(lotId, quantity, reason, _user.UserId).ConfigureAwait(False)
    End Function
End Class
