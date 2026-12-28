Imports System.Collections.Generic
Imports System.Threading.Tasks

''' <summary>Customer orders. Every change checks the role first; the rules themselves are in the stored procedures.</summary>
Public Class OrderService
    Private ReadOnly _orders As OrderRepository
    Private ReadOnly _user As UserAccount

    Public Sub New(orders As OrderRepository, user As UserAccount)
        _orders = orders
        _user = user
    End Sub

    Public Function GetListAsync() As Task(Of List(Of CustomerOrder))
        Return _orders.GetListAsync()
    End Function

    Public Function GetToProduceAsync() As Task(Of List(Of CustomerOrder))
        Return _orders.GetToProduceAsync()
    End Function

    ''' <summary>Saves a pending order and returns its id.</summary>
    Public Async Function CreateAsync(customer As String, contact As String, productId As Integer, quantity As Decimal, dueDate As Date, remarks As String) As Task(Of Integer)
        _user.CheckCanEdit()
        Return Await _orders.CreateAsync(customer, contact, productId, quantity, dueDate, remarks, _user.UserId).ConfigureAwait(False)
    End Function

    Public Async Function ConfirmAsync(orderId As Integer) As Task
        _user.CheckCanEdit()
        Await _orders.ConfirmAsync(orderId, _user.UserId).ConfigureAwait(False)
    End Function

    ''' <summary>The customer got the products: stock out and order closed, all of it or nothing.</summary>
    Public Async Function CompleteAsync(orderId As Integer) As Task
        _user.CheckCanEdit()
        Await _orders.CompleteAsync(orderId, _user.UserId).ConfigureAwait(False)
    End Function

    Public Async Function CancelAsync(orderId As Integer, reason As String) As Task
        _user.CheckCanEdit()
        Await _orders.CancelAsync(orderId, reason, _user.UserId).ConfigureAwait(False)
    End Function
End Class
