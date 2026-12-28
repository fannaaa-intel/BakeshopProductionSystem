Imports System.Collections.Generic
Imports System.Drawing
Imports System.Linq
Imports System.Threading.Tasks
Imports System.Windows.Forms

''' <summary>A page with filters, a search, a table and the details of the chosen row. All rows are in memory, so filter and search answer at once.</summary>
Public MustInherit Class ListPage(Of T As Class)
    Inherits AppPage

    Protected ReadOnly Filters As New FilterChips With {.Dock = DockStyle.Left, .AccessibleName = "Filter"}
    Protected ReadOnly Grid As New AppGrid With {.Dock = DockStyle.Fill}
    Protected ReadOnly Details As New SideDetails With {.Dock = DockStyle.Fill}
    Private ReadOnly _top As New Panel With {.Dock = DockStyle.Top, .Height = 52, .Padding = New Padding(0, 0, 0, 16)}
    Private ReadOnly _search As New AppTextBox With {.Dock = DockStyle.Right, .Width = 230, .Icon = Icons.Search, .MaxLength = 60}
    Private ReadOnly _addButton As New AppButton With {.Icon = Icons.Add, .Kind = ButtonKind.Primary, .AutoSize = True, .Dock = DockStyle.Right}
    Private ReadOnly _tips As New ToolTip()
    Private ReadOnly _canAdd As Boolean

    Private _all As New List(Of T)
    Private _wantedKey As Integer
    Private _isResetting As Boolean

    ''' <summary>An empty addText leaves the button out. The page adds its chips and columns, and then calls FinishLayout.</summary>
    Protected Sub New(title As String, searchHint As String, addText As String)
        Me.Title = title
        _canAdd = addText <> ""
        SuspendLayout()
        Padding = New Padding(24, 20, 24, 20)
        Grid.AccessibleName = title
        _search.Hint = searchHint
        _search.AccessibleName = searchHint
        _addButton.Text = addText
        _top.Controls.Add(Filters)
        _top.Controls.Add(_search)
        If _canAdd Then
            _top.Controls.Add(New Panel With {.Dock = DockStyle.Right, .Width = 12})
            _top.Controls.Add(_addButton)
        End If
        Dim holder As New Panel With {.Dock = DockStyle.Right, .Width = 336, .Padding = New Padding(16, 0, 0, 0)}
        holder.Controls.Add(Details)
        Controls.Add(Grid)
        Controls.Add(holder)
        Controls.Add(_top)
        KeepRoomFor(_top, _search)
        If _canAdd Then _tips.SetToolTip(_addButton, "Ctrl+N")
    End Sub

    Protected Sub FinishLayout()
        ResumeLayout(True)
        Grid.Loading = True
        AddHandler Filters.ChosenChanged, AddressOf OnFilter
        AddHandler _search.TextChanged, AddressOf OnFilter
        AddHandler _addButton.Click, Sub() OnAdd()
        AddHandler Grid.CurrentCellChanged, Sub() If Not Grid.IsFilling Then ShowSelected()
        AddHandler Grid.EmptyActionClick, AddressOf OnEmptyAction
    End Sub

    ' ---------- What each page decides ----------

    Protected MustOverride Function ReadAsync() As Task(Of List(Of T))
    Protected MustOverride Function KeyOf(row As T) As Integer
    ''' <summary>Everything on the row that may change, in one text.</summary>
    Protected MustOverride Function LookOf(row As T) As String
    Protected MustOverride Function IsIn(row As T, filter As String) As Boolean
    ''' <summary>The texts that the search looks in.</summary>
    Protected MustOverride Function WordsOf(row As T) As String()
    ''' <summary>What to say if there are no rows at all.</summary>
    Protected MustOverride ReadOnly Property NothingYet As String
    Protected MustOverride Sub ShowRow(row As T)

    Protected Overridable Sub OnAdd()
    End Sub

    ' ---------- Showing ----------

    Protected ReadOnly Property Selected As T
        Get
            Dim shown = TryCast(Grid.CurrentRow?.DataBoundItem, T)
            If shown Is Nothing Then Return Nothing
            ' The table keeps its rows while they look the same. The newest reading knows more than the table shows.
            Dim key = KeyOf(shown)
            Return If(_all.FirstOrDefault(Function(r) KeyOf(r) = key), shown)
        End Get
    End Property

    ''' <summary>Shows this row after the next reading, whatever the filter was.</summary>
    Protected Sub Want(key As Integer)
        _wantedKey = key
        Reset("")
    End Sub

    ''' <summary>Clears the search and chooses a filter.</summary>
    Protected Sub Reset(filter As String)
        _isResetting = True
        _search.Text = ""
        Filters.Choose(filter)
        _isResetting = False
        Grid.ForgetRows()
        If HasData Then ShowRows(0)
    End Sub

    Public Overrides Sub Open(request As PageRequest)
        If request.Filter <> "" Then Reset(request.Filter)
        Grid.Focus()
    End Sub

    Public Overrides Function FocusSearch() As Boolean
        _search.FocusText()
        Return True
    End Function

    Public Overrides Function StartNew() As Boolean
        If _canAdd Then OnAdd()
        Return _canAdd
    End Function

    Private Sub OnFilter(sender As Object, e As EventArgs)
        If _isResetting OrElse Not HasData Then Return
        Grid.ForgetRows()
        ShowRows(0)
    End Sub

    Protected Overrides Async Function LoadAsync() As Task
        _all = Await ReadAsync()
        If IsDisposed Then Return
        Grid.Loading = False
        Dim wanted = _wantedKey
        _wantedKey = 0
        ShowRows(wanted)
    End Function

    Private Sub ShowRows(selectKey As Integer)
        Dim words = _search.Text.Trim()
        Dim found = _all.Where(Function(r) WordsOf(r).Any(Function(w) w.IndexOf(words, StringComparison.CurrentCultureIgnoreCase) >= 0)).ToList()
        For Each code In Filters.Keys
            Filters.SetCount(code, found.Where(Function(r) IsIn(r, code)).Count())
        Next
        If _all.Count = 0 Then
            Grid.SetEmptyMessage(NothingYet, If(_canAdd, _addButton.Text, ""))
        ElseIf words = "" Then
            Grid.SetEmptyMessage("Nothing here.", "Show all")
        Else
            Grid.SetEmptyMessage("Nothing matches your search.", "Clear search")
        End If
        Grid.SetRows(found.Where(Function(r) IsIn(r, Filters.Chosen)).ToList(), AddressOf KeyOf, AddressOf LookOf, selectKey)
        ShowSelected()
    End Sub

    Private _shownKey As Integer

    Private Sub ShowSelected()
        Dim row = Selected
        Dim key = If(row Is Nothing, 0, KeyOf(row))
        If key <> _shownKey Then Details.ShowProblem("")
        _shownKey = key
        If row Is Nothing Then Details.Clear() Else ShowRow(row)
    End Sub

    Protected Overrides Sub ShowLoadFailed(message As String)
        Grid.Loading = False
        Grid.SetEmptyMessage(message, "Try again")
    End Sub

    Private Async Sub OnEmptyAction(sender As Object, e As EventArgs)
        If Not HasData Then
            Await RefreshAsync()
        ElseIf _all.Count = 0 Then
            OnAdd()
        Else
            Reset("")
        End If
    End Sub

    ' ---------- Changing ----------

    ''' <summary>Does something at once, without a window. A broken rule shows above the buttons.</summary>
    Protected Async Sub RunNow(work As Func(Of Task), doneMessage As String, logName As String)
        Dim key = _shownKey
        Details.ShowProblem("")
        Details.Working = True
        Try
            Await work()
            If IsDisposed Then Return
            Toast.Show(Me, ToastKind.Success, doneMessage)
        Catch ex As Exception
            Dim message = AppErrors.MessageFor(ex, logName)
            If IsDisposed Then Return
            If key = _shownKey Then Details.ShowProblem(message)
        End Try
        ' The second click of a double-click must not reach the next row, which may take this place
        TellDataChanged()
        Await Task.Delay(SystemInformation.DoubleClickTime)
        If Not IsDisposed Then Details.Working = False
    End Sub

    ''' <summary>Opens a window. True if it did its work. The list is read again in any case, because somebody else may have changed it.</summary>
    Protected Function ShowDialogFor(dialog As ActionDialog, doneMessage As Func(Of String)) As Boolean
        Dim isDone = False
        Using dialog
            isDone = dialog.ShowOver(FindForm()) = DialogResult.OK
            If isDone Then Toast.Show(Me, ToastKind.Success, doneMessage())
        End Using
        TellDataChanged()
        Return isDone
    End Function

    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing Then _tips.Dispose()
        MyBase.Dispose(disposing)
    End Sub
End Class
