Imports System.Collections.Generic
Imports System.Drawing
Imports System.Linq
Imports System.Reflection
Imports System.Threading.Tasks
Imports System.Windows.Forms

''' <summary>Test builds only. Shows every shared control in every state. The table shows real rows from the database.</summary>
Public Class GalleryForm
    Inherits Form

    Private ReadOnly _productions As New ProductionRepository(New Database(AppSettings.ConnectionString))
    Private ReadOnly _page As New Panel With {.Dock = DockStyle.Fill, .AutoScroll = True, .BackColor = Theme.Back, .Padding = New Padding(24, 20, 24, 24)}
    Private ReadOnly _stack As New TableLayoutPanel With {.Dock = DockStyle.Top, .AutoSize = True, .ColumnCount = 1}
    Private ReadOnly _grid As New AppGrid With {.Dock = DockStyle.Fill, .AccessibleName = "Productions"}
    Private ReadOnly _steps As New StatusSteps With {.Dock = DockStyle.Top}
    Private ReadOnly _detailTitle As New Label With {.AutoSize = True, .Font = Theme.PanelTitleFont, .ForeColor = Theme.Text, .UseMnemonic = False, .Margin = New Padding(0)}
    Private ReadOnly _detailPill As New StatusPill With {.Margin = New Padding(3, 8, 3, 8)}
    Private ReadOnly _detailBar As New AppProgressBar With {.Margin = New Padding(3, 4, 3, 16)}

    Public Sub New()
        SuspendLayout()
        Text = "Control gallery (test build)"
        Font = Theme.BodyFont
        BackColor = Theme.Back
        AutoScaleDimensions = New SizeF(96, 96)
        AutoScaleMode = AutoScaleMode.Dpi
        MinimumSize = New Size(900, 600)
        ClientSize = New Size(1366, 768)
        StartPosition = FormStartPosition.CenterScreen
        WindowState = FormWindowState.Maximized
        KeyPreview = True

        _stack.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        AddTableSection()
        AddButtonSection()
        AddSmallSection()
        AddMessageSection()
        AddColorSection()
        AddTypeSection()
        _page.AutoScrollMinSize = New Size(Theme.Px(1260), 0)
        _page.Controls.Add(_stack)
        Controls.Add(_page)
        ResumeLayout(True)
    End Sub

    Protected Overrides Async Sub OnShown(e As EventArgs)
        MyBase.OnShown(e)
        Await LoadRowsAsync()
    End Sub

    Protected Overrides Sub OnKeyDown(e As KeyEventArgs)
        MyBase.OnKeyDown(e)
        If e.KeyCode = Keys.F5 Then RunSafely(AddressOf LoadRowsAsync)
    End Sub

    ' ---------- Sections ----------

    Private Sub AddTableSection()
        _grid.AddTextColumn(NameOf(ProductionOrder.ProductionNo), "Production no.", 17)
        _grid.AddTextColumn(NameOf(ProductionOrder.ProductName), "Finished product", 20)
        _grid.AddDrawnColumn(NameOf(ProductionOrder.Status), "Status", 17)
        _grid.AddDrawnColumn(NameOf(ProductionOrder.Produced), "Produced", 20)
        _grid.AddNumberColumn(NameOf(ProductionOrder.PlannedQty), "Planned", 11)
        _grid.AddTextColumn(NameOf(ProductionOrder.ScheduledDate), "Scheduled", 15, Display.DateFormat)
        _grid.SetEmptyMessage("No productions yet. Create the first one.", "New production")
        AddHandler _grid.SelectionChanged, Sub() ShowDetails()
        AddHandler _grid.EmptyActionClick, Sub() Toast.Show(Me, ToastKind.Info, "New production clicked")

        Dim tools = NewFlow()
        AddTool(tools, "Load from database", Icons.Refresh, AddressOf LoadRowsAsync)
        AddTool(tools, "Light up selected row", "",
            Function()
                If _grid.CurrentRow IsNot Nothing Then _grid.HighlightRow(_grid.CurrentRow.Index)
                Return Task.CompletedTask
            End Function)
        AddTool(tools, "Loading for 3 seconds", "",
            Async Function()
                _grid.Loading = True
                Await Task.Delay(3000)
                _grid.Loading = False
            End Function)
        AddTool(tools, "Empty", "",
            Function()
                _grid.DataSource = New List(Of ProductionOrder)
                Return Task.CompletedTask
            End Function)

        Dim detail As New AppPanel With {.Dock = DockStyle.Fill, .Margin = New Padding(16, 0, 0, 0)}
        Dim detailStack As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 1, .BackColor = Theme.Surface}
        _detailBar.Dock = DockStyle.Top
        detailStack.Controls.Add(_detailTitle)
        detailStack.Controls.Add(_detailPill)
        detailStack.Controls.Add(_detailBar)
        detailStack.Controls.Add(_steps)
        detail.Controls.Add(detailStack)

        Dim split As New TableLayoutPanel With {.Dock = DockStyle.Top, .Height = 536, .ColumnCount = 2, .RowCount = 1, .Margin = New Padding(0)}
        split.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        split.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 320))
        split.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
        _grid.Margin = New Padding(0)
        split.Controls.Add(_grid, 0, 0)
        split.Controls.Add(detail, 1, 0)

        AddTitle("Table, status, progress and status steps", "Live rows from v_production_orders, read as bakeshop_app. Click a row. F5 loads again.")
        _stack.Controls.Add(tools)
        _stack.Controls.Add(split)
    End Sub

    Private Sub AddButtonSection()
        AddTitle("Buttons", "Try them with the mouse and with Tab, Space and Enter.")
        Dim table As New TableLayoutPanel With {.AutoSize = True, .ColumnCount = 7, .BackColor = Theme.Surface, .Margin = New Padding(0)}
        For Each header In {"", "Normal", "Hover", "Pressed", "Focused", "Disabled", "Working"}
            table.Controls.Add(NewLabel(header, Theme.SmallStrongFont, Theme.Muted))
        Next
        For Each sample In {
            (Kind:=ButtonKind.Primary, Text:="Start production", Icon:=Icons.Play),
            (Kind:=ButtonKind.Primary, Text:="Save as planned", Icon:=""),
            (Kind:=ButtonKind.Secondary, Text:="Record output", Icon:=""),
            (Kind:=ButtonKind.Danger, Text:="Cancel production", Icon:="")}
            table.Controls.Add(NewLabel(sample.Kind.ToString(), Theme.BodyFont, Theme.Text))
            For Each look In {AppButton.LookState.Live, AppButton.LookState.Hover, AppButton.LookState.Pressed, AppButton.LookState.Focused}
                table.Controls.Add(NewButton(sample.Kind, sample.Text, sample.Icon, Sub(b) b.PreviewLook = look))
            Next
            table.Controls.Add(NewButton(sample.Kind, sample.Text, sample.Icon, Sub(b) b.Enabled = False))
            table.Controls.Add(NewButton(sample.Kind, sample.Text, sample.Icon, Sub(b) b.Working = True))
        Next
        AddInPanel(table)
    End Sub

    Private Sub AddSmallSection()
        AddTitle("Status pills and progress bars", "")
        Dim pills = NewFlow()
        For Each item In {("PLANNED", "Planned"), ("IN_PROGRESS", "In progress"), ("COMPLETED", "Completed"), ("CANCELLED", "Cancelled"),
                          ("EXPIRED", "Expired"), ("EXPIRING_SOON", "Expiring soon"), ("OK", "OK")}
            Dim pill As New StatusPill With {.Margin = New Padding(0, 0, 12, 0)}
            pill.SetStatus(item.Item1, item.Item2)
            pills.Controls.Add(pill)
        Next
        Dim bars = NewFlow()
        bars.Margin = New Padding(0, 16, 0, 0)
        For Each percent In {0, 1, 25, 60, 100}
            Dim bar As New AppProgressBar With {.Width = 160, .Margin = New Padding(0, 8, 8, 0)}
            bar.SetProgress(percent, 100, animate:=False)
            bars.Controls.Add(bar)
            bars.Controls.Add(NewLabel(percent & "%", Theme.SmallFont, Theme.Muted))
        Next
        Dim both As New TableLayoutPanel With {.AutoSize = True, .ColumnCount = 1, .BackColor = Theme.Surface, .Margin = New Padding(0)}
        both.Controls.Add(pills)
        both.Controls.Add(bars)
        AddInPanel(both)

        AddTitle("Status steps", "Every state. In the panel above, the steps come from the selected production.")
        Dim row = NewFlow()
        row.Controls.Add(NewSteps(StepState.Current, StepState.Waiting, StepState.Waiting, "Planned", "In progress", "Completed"))
        row.Controls.Add(NewSteps(StepState.Done, StepState.Current, StepState.Waiting, "Planned", "In progress", "Completed"))
        row.Controls.Add(NewSteps(StepState.Done, StepState.Done, StepState.Done, "Planned", "In progress", "Completed"))
        row.Controls.Add(NewSteps(StepState.Done, StepState.Stopped, Nothing, "Planned", "Cancelled", ""))
        AddInPanel(row)
    End Sub

    Private Sub AddMessageSection()
        AddTitle("Toast messages and errors", "They close after 4 seconds or when clicked. The error details are in the log file.")
        Dim tools = NewFlow()
        AddTool(tools, "Success", "", Function() ShowToast(ToastKind.Success, "Production completed"))
        AddTool(tools, "Information", "", Function() ShowToast(ToastKind.Info, "Your list is up to date"))
        AddTool(tools, "Broken rule from the database", "",
            Async Function()
                ' Quantity 0 is always refused, so nothing is saved
                Await _productions.CreateAsync(20, 0D, Date.Today, "", 1)
            End Function)
        AddTool(tools, "Unexpected error", "",
            Function()
                Throw New InvalidOperationException("Test error from the control gallery")
            End Function)
        AddTool(tools, "Open the log folder", "",
            Function()
                IO.Directory.CreateDirectory(AppLog.Folder)
                Process.Start(AppLog.Folder)
                Return Task.CompletedTask
            End Function)
        AddInPanel(tools)
    End Sub

    Private Sub AddColorSection()
        AddTitle("Colours", "Every colour in Theme.vb.")
        Dim table As New TableLayoutPanel With {.AutoSize = True, .ColumnCount = 12, .Margin = New Padding(0)}
        For Each entry In GetType(Theme).GetProperties(BindingFlags.Public Or BindingFlags.Static).Where(Function(p) p.PropertyType Is GetType(Color))
            Dim color = DirectCast(entry.GetValue(Nothing), Color)
            Dim swatch As New AppPanel With {.Size = New Size(56, 36), .BackColor = color, .Margin = New Padding(0, 0, 8, 12)}
            Dim name = NewLabel(entry.Name & Environment.NewLine & ColorTranslator.ToHtml(color), Theme.SmallFont, Theme.Text)
            name.AutoSize = False
            name.Size = New Size(112, 40)
            name.Margin = New Padding(0, 0, 12, 8)
            table.Controls.Add(swatch)
            table.Controls.Add(name)
        Next
        AddInPanel(table)
    End Sub

    Private Sub AddTypeSection()
        AddTitle("Type", "")
        Dim lines As New TableLayoutPanel With {.AutoSize = True, .ColumnCount = 1, .BackColor = Theme.Surface, .Margin = New Padding(0)}
        For Each sample In {
            (Font:=Theme.LargeNumberFont, Text:="1,234"), (Font:=Theme.PageTitleFont, Text:="Page title, 15 pt"),
            (Font:=Theme.PanelTitleFont, Text:="Window or panel title, 14 pt"), (Font:=Theme.BodyFont, Text:="Body, tables, 10.5 pt"),
            (Font:=Theme.BodyStrongFont, Text:="Buttons, 10.5 pt"), (Font:=Theme.SmallFont, Text:="Hints, 9.75 pt"),
            (Font:=Theme.SmallStrongFont, Text:="Labels and table headers, 9.75 pt")}
            lines.Controls.Add(NewLabel(sample.Text, sample.Font, Theme.Text))
        Next
        AddInPanel(lines)
    End Sub

    ' ---------- Data ----------

    Private Async Function LoadRowsAsync() As Task
        _grid.Loading = True
        Try
            _grid.DataSource = (Await _productions.GetListAsync(New ProductionFilter())).Rows
        Catch ex As Exception
            AppErrors.Show(Me, ex, "Gallery, load productions")
        Finally
            _grid.Loading = False
        End Try
    End Function

    Private Sub ShowDetails()
        Dim order = TryCast(_grid.CurrentRow?.DataBoundItem, ProductionOrder)
        If order Is Nothing Then Return
        _detailTitle.Text = order.ProductName
        _detailPill.SetStatus(order.StatusCode, order.StatusName)
        _detailBar.SetProgress(order.GoodQty, order.PlannedQty)

        Dim steps As New List(Of StatusStep) From {NewStep("Planned", order.CreatedAt, order.CreatedBy, order.StatusCode = "PLANNED")}
        If order.StartedAt.HasValue OrElse Not order.CancelledAt.HasValue Then
            steps.Add(NewStep("In progress", order.StartedAt, order.StartedBy, order.StatusCode = "IN_PROGRESS"))
        End If
        If order.CancelledAt.HasValue Then
            Dim cancelled = NewStep("Cancelled", order.CancelledAt, order.CancelledBy, False)
            cancelled.State = StepState.Stopped
            cancelled.Details.Add(order.CancelReason)
            steps.Add(cancelled)
        Else
            steps.Add(NewStep("Completed", order.CompletedAt, order.CompletedBy, False))
        End If
        _steps.SetSteps(steps)
    End Sub

    Private Shared Function NewStep(title As String, at As Date?, by As String, isCurrent As Boolean) As StatusStep
        Dim item As New StatusStep With {.Title = title}
        If at.HasValue Then
            item.Details.Add(Display.DateAndTime(at.Value))
            item.Details.Add(by)
            item.State = If(isCurrent, StepState.Current, StepState.Done)
        End If
        Return item
    End Function

    ' ---------- Small helpers ----------

    Private Async Sub RunSafely(work As Func(Of Task))
        Try
            Await work()
        Catch ex As Exception
            AppErrors.Show(Me, ex, "Gallery")
        End Try
    End Sub

    Private Function ShowToast(kind As ToastKind, message As String) As Task
        Toast.Show(Me, kind, message)
        Return Task.CompletedTask
    End Function

    ' A button that shows it is working until its task ends
    Private Sub AddTool(target As Control, text As String, icon As String, work As Func(Of Task))
        Dim button = NewButton(ButtonKind.Secondary, text, icon, Nothing)
        AddHandler button.Click,
            Async Sub()
                button.Working = True
                Try
                    Await work()
                Catch ex As Exception
                    AppErrors.Show(Me, ex, "Gallery, " & text)
                Finally
                    button.Working = False
                End Try
            End Sub
        target.Controls.Add(button)
    End Sub

    Private Shared Function NewButton(kind As ButtonKind, text As String, icon As String, change As Action(Of AppButton)) As AppButton
        Dim button As New AppButton With {.Kind = kind, .Text = text, .Icon = icon, .AutoSize = True, .Margin = New Padding(0, 0, 12, 12)}
        change?.Invoke(button)
        Return button
    End Function

    Private Shared Function NewSteps(first As StepState, second As StepState, third As StepState?, ParamArray titles As String()) As StatusSteps
        Dim states = {first, second}.Concat(If(third.HasValue, {third.Value}, Array.Empty(Of StepState)())).ToArray()
        Dim control As New StatusSteps With {.Width = 220, .Margin = New Padding(0, 0, 24, 0)}
        control.SetSteps(states.Select(Function(s, i) New StatusStep With {.Title = titles(i), .State = s}))
        Return control
    End Function

    Private Shared Function NewLabel(text As String, font As Font, color As Color) As Label
        Return New Label With {.Text = text, .Font = font, .ForeColor = color, .AutoSize = True, .Margin = New Padding(0, 6, 16, 8), .UseMnemonic = False}
    End Function

    Private Shared Function NewFlow() As FlowLayoutPanel
        Return New FlowLayoutPanel With {.AutoSize = True, .AutoSizeMode = AutoSizeMode.GrowAndShrink, .Dock = DockStyle.Top, .Margin = New Padding(0)}
    End Function

    Private Sub AddTitle(title As String, hint As String)
        Dim heading = NewLabel(title, Theme.PanelTitleFont, Theme.Text)
        heading.Margin = New Padding(0, If(_stack.Controls.Count = 0, 0, 28), 0, If(hint = "", 12, 0))
        _stack.Controls.Add(heading)
        If hint = "" Then Return
        Dim line = NewLabel(hint, Theme.SmallFont, Theme.Muted)
        line.Margin = New Padding(0, 0, 0, 12)
        _stack.Controls.Add(line)
    End Sub

    Private Sub AddInPanel(content As Control)
        Dim panel As New AppPanel With {.AutoSize = True, .AutoSizeMode = AutoSizeMode.GrowAndShrink, .Dock = DockStyle.Top, .Margin = New Padding(0)}
        content.BackColor = Theme.Surface
        content.Dock = DockStyle.Top
        panel.Controls.Add(content)
        _stack.Controls.Add(panel)
    End Sub
End Class
