Imports System.Threading.Tasks
Imports System.Drawing
Imports System.Windows.Forms

''' <summary>What the user wants to see. Empty ids mean the whole page.</summary>
Public Class PageRequest
    Public Property Page As PageName
    Public Property ProductId As Integer
    Public Property ProductionId As Integer
    Public Property LotId As Integer
    Public Property ItemId As Integer
    Public Property OrderId As Integer
    ''' <summary>Clears the filters of the page first.</summary>
    Public Property ShowAll As Boolean
    ''' <summary>The filter to choose on the page, for example "LOW".</summary>
    Public Property Filter As String = ""
    ''' <summary>The clicked thing in words, for example "PRD-000008, Pandesal".</summary>
    Public Property Label As String = ""
End Class

Public Enum PageName
    Dashboard
    Productions
    NewProduction
    Orders
    StockManagement
    Ingredients
    Stock
    Movements
    Products
    Bom
    Reports
    Users
    Company
    SystemLog
    Backup
End Enum

''' <summary>One page in the main window.</summary>
Public Class AppPage
    Inherits UserControl

    Private _isLoading As Boolean
    Private _loadAgain As Boolean

    ''' <summary>The page wants to go to another page.</summary>
    Public Event OpenRequested(request As PageRequest)

    ''' <summary>Something was saved: the counts and the dashboard must be read again.</summary>
    Public Event DataChanged()

    Public Sub New()
        ' The main window calls Theme.ScaleOnce when the page is complete
        AutoScaleMode = AutoScaleMode.None
        Font = Theme.BodyFont
        BackColor = Theme.Back
        Dock = DockStyle.Fill
        DoubleBuffered = True
    End Sub

    ''' <summary>The words in the top bar.</summary>
    Public Property Title As String = ""

    ''' <summary>True after the first time the page got its data.</summary>
    Protected Property HasData As Boolean

    ''' <summary>The last reading failed, so the page may show older data.</summary>
    Public Property RefreshFailed As Boolean

    ''' <summary>Called each time the page is opened, before the data is read again.</summary>
    Public Overridable Sub Open(request As PageRequest)
    End Sub

    ''' <summary>Ctrl+F. False if this page has no search.</summary>
    Public Overridable Function FocusSearch() As Boolean
        Return False
    End Function

    ''' <summary>Ctrl+N. False if this page has nothing of its own to add.</summary>
    Public Overridable Function StartNew() As Boolean
        Return False
    End Function

    ''' <summary>Ctrl+S, on a page with boxes to fill in.</summary>
    Public Overridable Sub SaveNow()
    End Sub

    ''' <summary>In a small window the search gets narrower, so it never lies under the filters.</summary>
    Protected Shared Sub KeepRoomFor(bar As Panel, search As AppTextBox)
        Dim full = search.Width
        AddHandler bar.Layout,
            Sub()
                Dim others = 0
                For Each part As Control In bar.Controls
                    If part IsNot search Then others += part.Width
                Next
                Dim wanted = Math.Max(Theme.Px(110), Math.Min(Theme.Px(full), bar.ClientSize.Width - others - Theme.Px(12)))
                If search.Width <> wanted Then search.Width = wanted
            End Sub
    End Sub

    ''' <summary>Reads the data of this page and shows it. Errors go to the caller.</summary>
    Protected Overridable Function LoadAsync() As Task
        Return Task.CompletedTask
    End Function

    ''' <summary>The first reading failed. Later failures keep the old rows, and the top bar says so.</summary>
    Protected Overridable Sub ShowLoadFailed(message As String)
    End Sub

    ''' <summary>Reads the data again. Never throws. Two calls at the same time become one after the other.</summary>
    Public Async Function RefreshAsync() As Task
        If _isLoading Then
            _loadAgain = True
            Return
        End If
        _isLoading = True
        Try
            Do
                _loadAgain = False
                Await LoadAsync()
                If IsDisposed Then Return
                ' If it is read again, the filter changed meanwhile and these rows are already old
                If Not _loadAgain Then HasData = True
                RefreshFailed = False
            Loop While _loadAgain
        Catch ex As Exception
            If IsDisposed Then Return
            If Not HasData Then
                ShowLoadFailed(AppErrors.LoadMessageFor(ex, "Load the page " & Title))
            ElseIf Not RefreshFailed Then
                ' Every 30 seconds the same error would only fill the log
                AppLog.WriteError("Refresh the page " & Title, ex)
            End If
            RefreshFailed = True
        Finally
            _isLoading = False
        End Try
    End Function

    Protected Sub RequestOpen(request As PageRequest)
        RaiseEvent OpenRequested(request)
    End Sub

    Protected Sub TellDataChanged()
        RaiseEvent DataChanged()
    End Sub
End Class
