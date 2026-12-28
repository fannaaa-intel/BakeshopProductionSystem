Imports System.Collections.Generic
Imports System.Linq
Imports System.Text.Json
Imports System.Threading.Tasks
Imports System.Windows.Forms

''' <summary>Hosts the dashboard web page. The page shows the data and says what was clicked. It decides nothing.</summary>
Public Class DashboardPage
    Inherits AppPage

    Private Shared ReadOnly PageJson As New JsonSerializerOptions With {.PropertyNamingPolicy = JsonNamingPolicy.CamelCase}

    Private ReadOnly _view As New WebPageView With {.Dock = DockStyle.Fill, .BackColor = Theme.Back}
    Private ReadOnly _user As UserAccount
    Private _data As DashboardData
    Private _isReady As Boolean
    Private _hasFailed As Boolean

    Public Event RefreshRequested()
    Public Event FindRequested()

    Public Sub New(user As UserAccount)
        _user = user
        Title = "Dashboard"
        Controls.Add(_view)
        AddHandler _view.MessageReceived, AddressOf OnPageMessage
        AddHandler _view.Restarting, Sub() _isReady = False
    End Sub

    Public Function OpenWebPageAsync() As Task
        Return _view.OpenAsync("dashboard/index.html")
    End Function

    Public Overrides Sub Open(request As PageRequest)
        _view.FocusPage()
    End Sub

    Public Sub ShowData(data As DashboardData)
        _data = data
        _hasFailed = False
        SendState()
    End Sub

    ''' <summary>The old figures stay, with a line that says from when they are.</summary>
    Public Sub ShowRefreshFailed()
        _hasFailed = True
        SendState()
    End Sub

    Private Sub SendState()
        If Not _isReady Then Return
        If _hasFailed Then
            SendToPage(New Dictionary(Of String, Object) From {{"type", "refreshFailed"}})
        ElseIf _data IsNot Nothing Then
            SendToPage(New Dictionary(Of String, Object) From {{"type", "dashboard"}, {"data", _data}})
        End If
    End Sub

    Private Sub SendToPage(message As Dictionary(Of String, Object))
        _view.Send(JsonSerializer.Serialize(message, PageJson))
    End Sub

    Private Sub OnPageMessage(json As String)
        Try
            Using message = JsonDocument.Parse(json)
                Dim root = message.RootElement
                Select Case root.GetProperty("type").GetString()
                    Case "ready"
                        ' Also comes after the page had to be loaded again
                        _isReady = True
                        SendToPage(New Dictionary(Of String, Object) From {{"type", "init"}, {"name", _user.FullName}, {"canEdit", _user.CanEdit}})
                        If _hasFailed AndAlso _data IsNot Nothing Then
                            SendToPage(New Dictionary(Of String, Object) From {{"type", "dashboard"}, {"data", _data}})
                        End If
                        SendState()
                        _view.Reveal()
                    Case "refresh"
                        RaiseEvent RefreshRequested()
                    Case "find"
                        RaiseEvent FindRequested()
                    Case "open"
                        RequestOpen(ReadRequest(root))
                End Select
            End Using
        Catch ex As Exception
            AppErrors.Show(Me, ex, "Dashboard page message")
        End Try
    End Sub

    Private Function ReadRequest(root As JsonElement) As PageRequest
        Dim id = root.GetProperty("id").GetInt32()
        Select Case root.GetProperty("page").GetString()
            Case "production"
                Return New PageRequest With {.Page = PageName.Productions, .ProductionId = id, .Label = ProductionLabel(id)}
            Case "lot"
                Return New PageRequest With {.Page = PageName.Stock, .LotId = id, .Label = LotLabel(id)}
            Case "item"
                Return New PageRequest With {.Page = PageName.Ingredients, .ItemId = id}
            Case "produced" : Return New PageRequest With {.Page = PageName.Productions, .ShowAll = True}
            Case "pending" : Return New PageRequest With {.Page = PageName.Orders, .Filter = "PENDING"}
            Case "low" : Return New PageRequest With {.Page = PageName.Ingredients, .Filter = "LOW"}
            Case "revenue" : Return New PageRequest With {.Page = PageName.Orders, .Filter = "COMPLETED"}
            Case Else
                Return New PageRequest With {.Page = PageName.NewProduction}
        End Select
    End Function

    Private Function ProductionLabel(id As Integer) As String
        If _data Is Nothing Then Return ""
        Dim bake = _data.Bakes.Concat(_data.NextBakes).Concat(_data.Recent).FirstOrDefault(Function(b) b.ProductionId = id)
        Return If(bake Is Nothing, "", $"{bake.ProductionNo}, {bake.ProductName}")
    End Function

    Private Function LotLabel(id As Integer) As String
        If _data Is Nothing Then Return ""
        Dim lot = _data.Materials.FirstOrDefault(Function(m) m.LotId = id)
        Return If(lot Is Nothing, "", $"{lot.ItemName}, {lot.Detail}")
    End Function
End Class
