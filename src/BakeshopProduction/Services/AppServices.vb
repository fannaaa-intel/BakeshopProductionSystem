''' <summary>All services for one signed-in person. The services check the role of this person.</summary>
Public Class AppServices
    Private ReadOnly _users As UserRepository

    Public ReadOnly Property User As UserAccount
    Public ReadOnly Property Dashboard As DashboardService
    Public ReadOnly Property Boms As BomService
    Public ReadOnly Property Productions As ProductionService
    Public ReadOnly Property Stock As StockService
    Public ReadOnly Property Orders As OrderService
    Public ReadOnly Property Items As ItemService
    Public ReadOnly Property Reports As ReportService
    Public ReadOnly Property Settings As SettingsService
    Public ReadOnly Property Backups As BackupService

    Public Sub New(database As Database, user As UserAccount)
        Me.User = user
        _users = New UserRepository(database)
        Dashboard = New DashboardService(New DashboardRepository(database))
        Boms = New BomService(New BomRepository(database))
        Stock = New StockService(New StockRepository(database), user)
        Productions = New ProductionService(New ProductionRepository(database), user)
        Orders = New OrderService(New OrderRepository(database), user)
        Items = New ItemService(New ItemRepository(database), user)
        Dim settings = New SettingsRepository(database)
        Me.Settings = New SettingsService(settings, user)
        Reports = New ReportService(New ReportRepository(database), settings)
        Backups = New BackupService(New BackupTool(database, AppSettings.MySqlBinFolder, AppSettings.BackupFolder, AppSettings.BackupLoginFile), settings, user)
    End Sub

    ''' <summary>False if an administrator switched this person off or gave them another role since they signed in.</summary>
    Public Async Function IsAccountUnchangedAsync() As Threading.Tasks.Task(Of Boolean)
        Return Await _users.GetRoleNowAsync(User.UserId).ConfigureAwait(False) = User.RoleName
    End Function
End Class
