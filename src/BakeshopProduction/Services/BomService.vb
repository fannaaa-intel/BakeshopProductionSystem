Imports System.Collections.Generic
Imports System.Threading.Tasks

''' <summary>The recipes. Viewing only: an administrator changes them in the database.</summary>
Public Class BomService
    Private ReadOnly _boms As BomRepository

    Public Sub New(boms As BomRepository)
        _boms = boms
    End Sub

    Public Function GetRecipesAsync() As Task(Of List(Of ProductRecipe))
        Return _boms.GetRecipesAsync()
    End Function
End Class
