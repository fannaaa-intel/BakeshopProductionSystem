Imports System.Collections.Generic
Imports System.Drawing
Imports System.Linq
Imports System.Threading.Tasks
Imports System.Windows.Forms

''' <summary>All productions with filters and search, and the details of the selected one (R4).</summary>
Public Class ProductionsPage
    Inherits AppPage

    Private ReadOnly _productions As ProductionService
    Private ReadOnly _canEdit As Boolean
    Private ReadOnly _filters As New FilterChips With {.Dock = DockStyle.Left, .AccessibleName = "Status"}
    Private ReadOnly _search As New AppTextBox With {.Dock = DockStyle.Right, .Width = 230, .Icon = Icons.Search, .Hint = "Search number or product", .AccessibleName = "Search number or product", .MaxLength = 60}
    Private ReadOnly _newButton As New AppButton With {.Text = "New production", .Icon = Icons.Add, .Kind = ButtonKind.Primary, .AutoSize = True, .Dock = DockStyle.Right}
    Private ReadOnly _grid As New AppGrid With {.Dock = DockStyle.Fill, .AccessibleName = "Productions"}
    Private ReadOnly _more As New Label With {.Dock = DockStyle.Bottom, .Height = 28, .TextAlign = ContentAlignment.BottomLeft, .Font = Theme.SmallFont, .ForeColor = Theme.Muted, .Visible = False}
    Private ReadOnly _details As ProductionDetails
    Private ReadOnly _typing As New Timer With {.Interval = 250}
    Private _wantedId As Integer
    Private _isResetting As Boolean

    Public Sub New(productions As ProductionService, canEdit As Boolean)
        _productions = productions
        _canEdit = canEdit
        _details = New ProductionDetails(canEdit) With {.Dock = DockStyle.Fill}
        Title = "Productions"
        SuspendLayout()
        Padding = New Padding(24, 20, 24, 20)

        _filters.AddChip("", "All")
        _filters.AddChip("PLANNED", "Planned")
        _filters.AddChip("IN_PROGRESS", "In progress")
        _filters.AddChip("COMPLETED", "Completed")
        _filters.AddChip("CANCELLED", "Cancelled")
        Dim top As New Panel With {.Dock = DockStyle.Top, .Height = 52, .Padding = New Padding(0, 0, 0, 16)}
        top.Controls.Add(_filters)
        top.Controls.Add(_search)
        If canEdit Then
            top.Controls.Add(New Panel With {.Dock = DockStyle.Right, .Width = 12})
            top.Controls.Add(_newButton)
        End If

        _grid.AddTextColumn(NameOf(ProductionOrder.ProductionNo), "Production no.", 18)
        _grid.AddDrawnColumn(NameOf(ProductionOrder.Product), "Product", 25)
        _grid.AddDrawnColumn(NameOf(ProductionOrder.Status), "Status", 17)
        _grid.AddDrawnColumn(NameOf(ProductionOrder.Produced), "Good pieces", 21)
        _grid.AddTextNumberColumn(NameOf(ProductionOrder.PlannedText), "Planned", 12)
        _grid.AddTextColumn(NameOf(ProductionOrder.ScheduledText), "Scheduled", 17)
        _grid.HideWhenNarrow(NameOf(ProductionOrder.PlannedText), 700)
        Dim side As New Panel With {.Dock = DockStyle.Right, .Width = 336, .Padding = New Padding(16, 0, 0, 0)}
        side.Controls.Add(_details)
        Controls.Add(_grid)
        Controls.Add(_more)
        Controls.Add(side)
        Controls.Add(top)
        ResumeLayout(True)

        _grid.Loading = True
        AddHandler _filters.ChosenChanged, Async Sub() Await NewListAsync()
        AddHandler _search.TextChanged,
            Sub()
                _typing.Stop()
                If Not _isResetting Then _typing.Start()
            End Sub
        AddHandler _typing.Tick,
            Async Sub()
                _typing.Stop()
                Await NewListAsync()
            End Sub
        AddHandler _newButton.Click, Sub() RequestOpen(New PageRequest With {.Page = PageName.NewProduction})
        AddHandler _grid.SelectionChanged, AddressOf OnSelected
        AddHandler _grid.EmptyActionClick, AddressOf OnEmptyAction
        AddHandler _details.ActionRequested, AddressOf OnAction
    End Sub

    Private ReadOnly Property Selected As ProductionOrder
        Get
            Return TryCast(_grid.CurrentRow?.DataBoundItem, ProductionOrder)
        End Get
    End Property

    Public Overrides Sub Open(request As PageRequest)
        If request.ProductionId <> 0 Then
            _wantedId = request.ProductionId
            ResetSearch("")
        End If
        _grid.Focus()
    End Sub

    Public Overrides Function FocusSearch() As Boolean
        _search.FocusText()
        Return True
    End Function

    ' Shows everything, or only what matches these words. The caller reads the list again.
    Private Sub ResetSearch(words As String)
        _isResetting = True
        If _filters.Chosen <> "" OrElse _search.Text <> words Then _grid.ForgetRows()
        _search.Text = words
        _filters.Choose("")
        _isResetting = False
    End Sub

    Private Async Function NewListAsync() As Task
        If _isResetting Then Return
        ' The old rows do not belong to the new filter, so they must not stay if reading fails
        HasData = False
        _grid.ForgetRows()
        Await RefreshAsync()
    End Function

    Protected Overrides Async Function LoadAsync() As Task
        Dim status = _filters.Chosen, words = _search.Text.Trim()
        Dim list = Await _productions.GetListAsync(status, words)
        If IsDisposed Then Return
        Dim wanted = _wantedId
        _wantedId = 0
        If wanted <> 0 AndAlso Not list.Rows.Any(Function(o) o.ProductionId = wanted) Then
            ' Older than the rows in the list: search for its number
            Dim old = Await _productions.GetAsync(wanted)
            If IsDisposed Then Return
            If old IsNot Nothing Then
                ResetSearch(old.ProductionNo)
                list = Await _productions.GetListAsync("", old.ProductionNo)
                If IsDisposed Then Return
            End If
        End If

        _filters.SetCount("", list.Counts.Values.Sum())
        For Each code In {"PLANNED", "IN_PROGRESS", "COMPLETED", "CANCELLED"}
            _filters.SetCount(code, If(list.Counts.ContainsKey(code), list.Counts(code), 0))
        Next
        _grid.Loading = False
        If status = "" AndAlso words = "" Then
            _grid.SetEmptyMessage(If(_canEdit, "No productions yet. Create the first one.", "No productions yet."), If(_canEdit, "New production", ""))
        Else
            _grid.SetEmptyMessage("Nothing matches your search.", "Clear search")
        End If
        _grid.SetRows(list.Rows, Function(o) o.ProductionId, Function(o) $"{o.StatusCode}|{o.GoodQty}|{o.RejectedQty}", wanted)
        _more.Visible = list.Rows.Count = ProductionRepository.MaxRows
        _more.Text = $"Showing the newest {ProductionRepository.MaxRows}. Search to find older ones."
        _details.ShowOrder(list.Rows.FirstOrDefault(Function(o) Selected IsNot Nothing AndAlso o.ProductionId = Selected.ProductionId))
        Await LoadHistoryAsync()
    End Function

    Protected Overrides Sub ShowLoadFailed(message As String)
        _grid.Loading = False
        _grid.SetRows(New List(Of ProductionOrder), Function(x) x.ProductionId, Function(x) "")
        _details.ShowOrder(Nothing)
        _grid.SetEmptyMessage(message, "Try again")
    End Sub

    Private Async Sub OnSelected(sender As Object, e As EventArgs)
        If _grid.IsFilling Then Return
        _details.ShowOrder(Selected)
        Try
            Await LoadHistoryAsync()
        Catch ex As Exception
            If Not IsDisposed Then AppErrors.Show(Me, ex, "Read the recorded pieces")
        End Try
    End Sub

    Private Async Function LoadHistoryAsync() As Task
        Dim order = Selected
        If order Is Nothing Then Return
        Dim outputs = Await _productions.GetOutputsAsync(order.ProductionId)
        If Not IsDisposed AndAlso Selected?.ProductionId = order.ProductionId Then _details.ShowHistory(outputs)
    End Function

    Private Async Sub OnEmptyAction(sender As Object, e As EventArgs)
        If Not HasData Then
            Await RefreshAsync()
        ElseIf _filters.Chosen <> "" OrElse _search.Text <> "" Then
            ResetSearch("")
            Await RefreshAsync()
        Else
            RequestOpen(New PageRequest With {.Page = PageName.NewProduction})
        End If
    End Sub

    ' ---------- The next step ----------

    Private Async Sub OnAction(action As ProductionAction)
        Dim order = Selected
        If order Is Nothing Then Return
        Select Case action
            Case ProductionAction.Start
                Await StartAsync(order)
            Case ProductionAction.Record
                Dim dialog As New RecordOutputDialog(_productions, order)
                ShowDialogFor(dialog, Function() $"{dialog.Recorded} recorded for {order.ProductionNo}")
            Case ProductionAction.Complete
                ShowDialogFor(New CompleteDialog(_productions, order), Function() $"Production {order.ProductionNo} completed")
            Case ProductionAction.Cancel
                ShowDialogFor(New CancelDialog(_productions, order), Function() $"Production {order.ProductionNo} cancelled")
        End Select
    End Sub

    Private Async Function StartAsync(order As ProductionOrder) As Task
        _details.ShowProblem("")
        _details.Working = True
        Try
            Await _productions.StartAsync(order.ProductionId)
            If IsDisposed Then Return
            Toast.Show(Me, ToastKind.Success, $"Production {order.ProductionNo} started")
        Catch ex As Exception
            Dim message = AppErrors.MessageFor(ex, "Start a production")
            If IsDisposed Then Return
            If Selected?.ProductionId = order.ProductionId Then _details.ShowProblem(message)
        Finally
            If Not IsDisposed Then _details.Working = False
        End Try
        TellDataChanged()
    End Function

    ' Somebody else may have changed it in the meantime, so the list is read again in any case
    Private Sub ShowDialogFor(dialog As ActionDialog, doneMessage As Func(Of String))
        Using dialog
            If dialog.ShowOver(FindForm()) = DialogResult.OK Then Toast.Show(Me, ToastKind.Success, doneMessage())
        End Using
        TellDataChanged()
    End Sub

    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing Then _typing.Dispose()
        MyBase.Dispose(disposing)
    End Sub
End Class
