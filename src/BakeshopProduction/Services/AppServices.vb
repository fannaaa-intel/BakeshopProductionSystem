''' <summary>All services for one signed-in person. The services check the role of this person.</summary>
Public Class AppServices
    Public ReadOnly Property User As UserAccount
    Public ReadOnly Property Dashboard As DashboardService
    Public ReadOnly Property Boms As BomService
    Public ReadOnly Property Productions As ProductionService
    Public ReadOnly Property Stock As StockService

    Public Sub New(database As Database, user As UserAccount)
        Me.User = user
        Dashboard = New DashboardService(New DashboardRepository(database))
        Boms = New BomService(New BomRepository(database))
        Stock = New StockService(New StockRepository(database), user)
        Productions = New ProductionService(New ProductionRepository(database), user)
    End Sub
End Class
