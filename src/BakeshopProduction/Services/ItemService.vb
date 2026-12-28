Imports System.Collections.Generic
Imports System.Threading.Tasks

''' <summary>The lists of ingredients and finished products. Only an administrator changes them.</summary>
Public Class ItemService
    Private ReadOnly _items As ItemRepository
    Private ReadOnly _user As UserAccount

    Public Sub New(items As ItemRepository, user As UserAccount)
        _items = items
        _user = user
    End Sub

    Public Function GetIngredientsAsync() As Task(Of List(Of Item))
        Return _items.GetListAsync(False)
    End Function

    Public Function GetProductsAsync() As Task(Of List(Of Item))
        Return _items.GetListAsync(True)
    End Function

    Public Function GetAllAsync() As Task(Of List(Of Item))
        Return _items.GetAllAsync()
    End Function

    Public Function GetUnitsAsync() As Task(Of List(Of Choice))
        Return _items.GetUnitsAsync()
    End Function

    Public Async Function SaveAsync(item As ItemInput) As Task
        _user.CheckIsAdmin()
        Await _items.SaveAsync(item, _user.UserId).ConfigureAwait(False)
    End Function

    ''' <summary>True if it was deleted, False if it has history and was only taken out of use.</summary>
    Public Async Function RemoveAsync(itemId As Integer) As Task(Of Boolean)
        _user.CheckIsAdmin()
        Return Await _items.RemoveAsync(itemId, _user.UserId).ConfigureAwait(False)
    End Function

    Public Async Function UseAgainAsync(itemId As Integer) As Task
        _user.CheckIsAdmin()
        Await _items.UseAgainAsync(itemId, _user.UserId).ConfigureAwait(False)
    End Function
End Class
