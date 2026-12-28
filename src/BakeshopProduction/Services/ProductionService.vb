Imports System.Collections.Generic
Imports System.Threading.Tasks

''' <summary>Everything about productions. Every change checks the role first; the rules themselves are in the stored procedures.</summary>
Public Class ProductionService
    Private ReadOnly _productions As ProductionRepository
    Private ReadOnly _user As UserAccount

    Public Sub New(productions As ProductionRepository, user As UserAccount)
        _productions = productions
        _user = user
    End Sub

    Public Function GetListAsync(filter As ProductionFilter) As Task(Of ProductionList)
        Return _productions.GetListAsync(filter)
    End Function

    Public Function GetAsync(productionId As Integer) As Task(Of ProductionOrder)
        Return _productions.GetAsync(productionId)
    End Function

    Public Function GetOutputsAsync(productionId As Integer) As Task(Of List(Of ProductionOutput))
        Return _productions.GetOutputsAsync(productionId)
    End Function

    Public Function CheckMaterialsAsync(productId As Integer, quantity As Decimal) As Task(Of List(Of MaterialCheck))
        Return _productions.CheckMaterialsAsync(productId, quantity)
    End Function

    ''' <summary>Saves a planned production and returns its id and number. orderId 0 means it is not for a customer order.</summary>
    Public Async Function CreateAsync(productId As Integer, orderId As Integer, quantity As Decimal, scheduled As Date, remarks As String) As Task(Of ProductionOrder)
        _user.CheckCanEdit()
        Dim id = Await If(orderId = 0, _productions.CreateAsync(productId, quantity, scheduled, remarks, _user.UserId),
                          _productions.CreateForOrderAsync(orderId, quantity, scheduled, remarks, _user.UserId)).ConfigureAwait(False)
        Try
            Return Await _productions.GetAsync(id).ConfigureAwait(False)
        Catch ex As Exception
            ' It is saved. An error message now would make the user save it a second time.
            AppLog.WriteError("Read a production that was just created", ex)
            Return New ProductionOrder With {.ProductionId = id}
        End Try
    End Function

    Public Async Function StartAsync(productionId As Integer) As Task
        _user.CheckCanEdit()
        Await _productions.StartAsync(productionId, _user.UserId).ConfigureAwait(False)
    End Function

    ''' <summary>Adds pieces to a production in progress. Stock does not change.</summary>
    Public Async Function RecordOutputAsync(productionId As Integer, good As Decimal, rejected As Decimal) As Task
        _user.CheckCanEdit()
        Await _productions.RecordOutputAsync(productionId, good, rejected, _user.UserId).ConfigureAwait(False)
    End Function

    ''' <summary>What completing will take out of stock and add to it.</summary>
    Public Function GetCompletionAsync(productionId As Integer) As Task(Of CompletionPreview)
        Return _productions.GetCompletionAsync(productionId)
    End Function

    ''' <summary>Materials out, good pieces in, production closed: all of it or nothing.</summary>
    Public Async Function CompleteAsync(productionId As Integer) As Task
        _user.CheckCanEdit()
        Await _productions.CompleteAsync(productionId, _user.UserId).ConfigureAwait(False)
    End Function

    Public Async Function CancelAsync(productionId As Integer, reason As String) As Task
        _user.CheckCanEdit()
        Await _productions.CancelAsync(productionId, reason, _user.UserId).ConfigureAwait(False)
    End Function
End Class
