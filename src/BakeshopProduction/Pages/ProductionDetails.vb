Imports System.Collections.Generic
Imports System.Drawing
Imports System.Linq
Imports System.Windows.Forms

Public Enum ProductionAction
    Start
    Record
    Complete
    Cancel
End Enum

''' <summary>The panel beside the productions list: figures, tray, steps, history, and the buttons this status and role allow.</summary>
Public Class ProductionDetails
    Inherits AppPanel

    Private Const HistoryRows As Integer = 3

    Private ReadOnly _canEdit As Boolean
    Private ReadOnly _stack As New StackPanel With {.Dock = DockStyle.Fill}
    Private ReadOnly _head As New Panel With {.Height = 64}
    Private ReadOnly _photo As New PhotoBox With {.Dock = DockStyle.Left, .Width = 64}
    Private ReadOnly _product As New Label With {.Dock = DockStyle.Top, .Height = 28, .Font = Theme.PanelTitleFont, .UseMnemonic = False, .AutoEllipsis = True, .TextAlign = ContentAlignment.BottomLeft}
    Private ReadOnly _number As New Label With {.Dock = DockStyle.Top, .Height = 22, .Font = Theme.SmallFont, .ForeColor = Theme.Muted, .UseMnemonic = False}
    Private ReadOnly _state As New Panel With {.Height = 46}
    Private ReadOnly _pill As New StatusPill With {.Top = 14}
    Private ReadOnly _batches As New Label With {.Dock = DockStyle.Right, .Width = 170, .TextAlign = ContentAlignment.MiddleRight, .Font = Theme.SmallFont, .ForeColor = Theme.Muted, .Padding = New Padding(0, 4, 0, 0)}
    Private ReadOnly _tray As New BunTray With {.Height = 52}
    Private ReadOnly _facts As New FactStrip With {.Height = 48}
    Private ReadOnly _steps As New StatusSteps()
    Private ReadOnly _customer As New Label With {.Font = Theme.SmallFont, .ForeColor = Theme.Text, .UseMnemonic = False, .AutoEllipsis = True, .Height = 38}
    Private ReadOnly _remarks As New Label With {.Font = Theme.SmallFont, .ForeColor = Theme.Text, .UseMnemonic = False, .AutoEllipsis = True}
    Private ReadOnly _history As New Label With {.Font = Theme.SmallFont, .ForeColor = Theme.Muted, .UseMnemonic = False}
    Private ReadOnly _tip As New ToolTip()
    Private ReadOnly _problem As New NoteBox With {.Dock = DockStyle.Bottom, .Visible = False}
    Private ReadOnly _buttonGap As New Panel With {.Dock = DockStyle.Bottom, .Height = 12}
    Private ReadOnly _buttons As New TableLayoutPanel With {.Dock = DockStyle.Bottom, .Height = 36, .ColumnCount = 2, .RowCount = 1}
    Private ReadOnly _main As New AppButton With {.Dock = DockStyle.Fill, .Kind = ButtonKind.Primary, .Margin = New Padding(0)}
    Private ReadOnly _second As New AppButton With {.Dock = DockStyle.Fill, .Margin = New Padding(8, 0, 0, 0)}
    Private _order As ProductionOrder
    Private _hasProblem As Boolean

    Public Event ActionRequested(action As ProductionAction)

    Public Sub New(canEdit As Boolean)
        _canEdit = canEdit
        AccessibleName = "Details"
        Dim words As New Panel With {.Dock = DockStyle.Fill, .Padding = New Padding(14, 4, 0, 0)}
        words.Controls.Add(_number)
        words.Controls.Add(_product)
        _head.Controls.Add(words)
        _head.Controls.Add(_photo)
        _state.Controls.Add(_pill)
        _state.Controls.Add(_batches)
        _buttons.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 51))
        _buttons.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 49))
        _buttons.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
        _buttons.Controls.Add(_main, 0, 0)
        _buttons.Controls.Add(_second, 1, 0)

        _stack.AddPart(_head, 0)
        _stack.AddPart(_state, 0)
        _stack.AddPart(_customer, 6)
        _stack.AddPart(_tray, 12)
        _stack.AddPart(_facts, 12)
        _stack.AddPart(_steps, 10)
        _stack.AddPart(_history, 10)
        _stack.AddPart(_remarks, 0)
        Controls.Add(_stack)
        Controls.Add(_problem)
        Controls.Add(_buttonGap)
        Controls.Add(_buttons)
        AddHandler _main.Click, Sub() RaiseEvent ActionRequested(CType(_main.Tag, ProductionAction))
        AddHandler _second.Click, Sub() RaiseEvent ActionRequested(CType(_second.Tag, ProductionAction))
        ShowOrder(Nothing)
    End Sub

    ''' <summary>True while an action waits for its answer: both buttons are off.</summary>
    Public WriteOnly Property Working As Boolean
        Set(value As Boolean)
            _main.Working = value
            _second.Enabled = Not value
        End Set
    End Property

    ''' <summary>Nothing hides everything.</summary>
    Public Sub ShowOrder(order As ProductionOrder)
        Dim isOther = order Is Nothing OrElse _order Is Nothing OrElse order.ProductionId <> _order.ProductionId
        _order = order
        If isOther Then
            ShowProblem("")
            ShowHistory(New List(Of ProductionOutput))
        End If
        For Each part In New Control() {_remarks, _customer, _facts, _state, _head}
            part.Visible = order IsNot Nothing
        Next
        ShowWhatFits()
        ShowButtons()
        If order Is Nothing Then Return

        _photo.SetPhoto(order.ImageFile, order.ProductName)
        _product.Text = order.ProductName
        _number.Text = $"{order.ProductionNo}, for {order.ScheduledText}"
        _customer.Visible = order.OrderId <> 0
        If order.OrderId <> 0 Then _customer.Text = $"For {order.OrderNo}, due {Display.DateOnly(order.DueDate.Value)}{Environment.NewLine}{order.CustomerName}"
        _pill.SetStatus(order.StatusCode, order.StatusName)
        _batches.Text = Display.Batches(order.PlannedBatches)
        _tray.SetProgress(order.GoodQty, order.PlannedQty, Not isOther)
        _facts.SetFacts("Planned", order.PlannedText, "Good", Display.Quantity(order.GoodQty, 0), "Rejected", Display.Quantity(order.RejectedQty, 0),
            If(order.StatusCode = "PLANNED" OrElse order.StatusCode = "IN_PROGRESS", "To make", "Not made"), Display.Quantity(order.StillToMake, 0))
        _steps.SetSteps(StepsOf(order))
        _remarks.Text = "Remarks: " & order.Remarks
        _remarks.Visible = order.Remarks <> ""
        _tip.SetToolTip(_remarks, order.Remarks)
        Dim lines = TextRenderer.MeasureText(_remarks.Text, _remarks.Font, New Size(ClientSize.Width - Padding.Horizontal, 0), TextFormatFlags.WordBreak).Height
        _remarks.Height = Math.Min(lines, Theme.Px(36)) + Theme.Px(2)
    End Sub

    ''' <summary>The pieces recorded, newest first.</summary>
    Public Sub ShowHistory(outputs As List(Of ProductionOutput))
        Dim lines = outputs.Take(HistoryRows).Select(
            Function(o) $"{o.RecordedAt:HH:mm}  {o.RecordedBy}  +{Display.Quantity(o.GoodQty, 0)}" & If(o.RejectedQty > 0, $", {Display.Quantity(o.RejectedQty, 0)} rejected", "")).ToList()
        If outputs.Count > HistoryRows Then lines.Add($"and {outputs.Count - HistoryRows} earlier")
        _history.Text = String.Join(Environment.NewLine, lines)
        _history.Visible = lines.Count > 0
        _history.Height = Theme.Px(4) + lines.Count * (_history.Font.Height + 1)
    End Sub

    Public Sub ShowProblem(message As String)
        _hasProblem = message <> ""
        _problem.SetNote(NoteKind.Bad, message)
        ShowWhatFits()
    End Sub

    ' On a low screen the figures are enough. The tray comes back when there is room.
    Private Sub ShowWhatFits()
        If _steps Is Nothing Then Return
        Dim isLow = Height < Theme.Px(540)
        _tray.Visible = _order IsNot Nothing AndAlso Not isLow
        _steps.Visible = _order IsNot Nothing AndAlso Not (isLow AndAlso _hasProblem)
    End Sub

    Protected Overrides Sub OnSizeChanged(e As EventArgs)
        MyBase.OnSizeChanged(e)
        ShowWhatFits()
    End Sub

    Private Sub ShowButtons()
        Dim canEdit = _canEdit AndAlso _order IsNot Nothing
        Select Case If(canEdit, _order.StatusCode, "")
            Case "PLANNED"
                SetButtons(ProductionAction.Start, ProductionAction.Cancel)
            Case "IN_PROGRESS"
                If _order.GoodQty > 0 Then
                    SetButtons(ProductionAction.Complete, ProductionAction.Record)
                ElseIf _order.RejectedQty > 0 Then
                    ' Materials were used, so it cannot be cancelled any more
                    SetButtons(ProductionAction.Record, Nothing)
                Else
                    SetButtons(ProductionAction.Record, ProductionAction.Cancel)
                End If
            Case Else
                SetButtons(Nothing, Nothing)
        End Select
    End Sub

    Private Sub SetButtons(main As ProductionAction?, second As ProductionAction?)
        SetButton(_main, main)
        SetButton(_second, second)
        If second.HasValue Then _second.Kind = If(second.Value = ProductionAction.Cancel, ButtonKind.Danger, ButtonKind.Secondary)
        _buttons.Visible = main.HasValue
    End Sub

    Private Shared Sub SetButton(button As AppButton, action As ProductionAction?)
        button.Visible = action.HasValue
        If Not action.HasValue Then Return
        button.Tag = action.Value
        Select Case action.Value
            Case ProductionAction.Start : button.Text = "Start production"
            Case ProductionAction.Record : button.Text = "Record output"
            Case ProductionAction.Complete : button.Text = "Complete production"
            Case ProductionAction.Cancel : button.Text = "Cancel production"
        End Select
    End Sub

    Private Shared Function StepsOf(order As ProductionOrder) As List(Of StatusStep)
        Dim steps As New List(Of StatusStep) From {
            NewStep("Planned", If(order.StatusCode = "PLANNED", StepState.Current, StepState.Done), order.CreatedAt, order.CreatedBy)}
        If order.CancelledAt.HasValue Then
            If order.StartedAt.HasValue Then steps.Add(NewStep("In progress", StepState.Done, order.StartedAt, order.StartedBy))
            Dim cancelled = NewStep("Cancelled", StepState.Stopped, order.CancelledAt, order.CancelledBy)
            cancelled.Details.Add(order.CancelReason)
            steps.Add(cancelled)
        Else
            steps.Add(NewStep("In progress", If(order.CompletedAt.HasValue, StepState.Done, If(order.StartedAt.HasValue, StepState.Current, StepState.Waiting)), order.StartedAt, order.StartedBy))
            steps.Add(NewStep("Completed", If(order.CompletedAt.HasValue, StepState.Done, StepState.Waiting), order.CompletedAt, order.CompletedBy))
        End If
        Return steps
    End Function

    Private Shared Function NewStep(title As String, state As StepState, moment As Date?, person As String) As StatusStep
        Dim item As New StatusStep With {.Title = title, .State = state}
        If moment.HasValue Then item.Details.Add($"{Display.DateAndTime(moment.Value)}, {person}")
        Return item
    End Function

    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing Then _tip.Dispose()
        MyBase.Dispose(disposing)
    End Sub
End Class
