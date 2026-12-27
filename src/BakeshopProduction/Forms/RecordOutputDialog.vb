Imports System.Threading.Tasks
Imports System.Windows.Forms

''' <summary>Records good and rejected pieces of a production in progress (R3). Shows the new total before saving.</summary>
Public Class RecordOutputDialog
    Inherits ActionDialog

    Private ReadOnly _productions As ProductionService
    Private ReadOnly _order As ProductionOrder
    Private ReadOnly _tray As New BunTray With {.Height = 60}
    Private ReadOnly _good As New AppTextBox With {.AccessibleName = "Good pieces", .Dock = DockStyle.Fill, .MaxLength = 9, .Hint = "0", .Margin = New Padding(0, 0, 8, 0)}
    Private ReadOnly _rejected As New AppTextBox With {.AccessibleName = "Rejected pieces", .Dock = DockStyle.Fill, .MaxLength = 9, .Hint = "0", .Margin = New Padding(8, 0, 0, 0)}
    Private ReadOnly _total As New Label With {.AutoSize = True, .Font = Theme.BodyStrongFont, .UseMnemonic = False}

    Public Sub New(productions As ProductionService, order As ProductionOrder)
        MyBase.New("Record output", "Record output", ButtonKind.Primary, 480)
        _productions = productions
        _order = order
        AddRow(New Label With {.AutoSize = True, .ForeColor = Theme.Muted, .UseMnemonic = False,
            .Text = $"{order.ProductionNo}, {order.ProductName}. {Display.Quantity(order.GoodQty, 0)} of {order.PlannedText} good pieces recorded so far."}, 14)
        AddRow(_tray, 14)

        Dim boxes As New TableLayoutPanel With {.ColumnCount = 2, .RowCount = 2, .Height = 60, .TabIndex = 0}
        boxes.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 50))
        boxes.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 50))
        boxes.RowStyles.Add(New RowStyle(SizeType.Absolute, 24))
        boxes.RowStyles.Add(New RowStyle(SizeType.Absolute, Theme.ControlHeight))
        boxes.Controls.Add(New Label With {.Text = "Good pieces", .Font = Theme.SmallStrongFont, .AutoSize = True, .Margin = New Padding(0)}, 0, 0)
        boxes.Controls.Add(New Label With {.Text = "Rejected pieces", .Font = Theme.SmallStrongFont, .AutoSize = True, .Margin = New Padding(8, 0, 0, 0)}, 1, 0)
        boxes.Controls.Add(_good, 0, 1)
        boxes.Controls.Add(_rejected, 1, 1)
        AddRow(boxes, 14)
        AddRow(_total, 14)
        Dim reminder As New NoteBox()
        reminder.SetNote(NoteKind.Info, "**Stock does not change yet.** It changes when you complete the production.")
        AddRow(reminder, 12)

        AddHandler _good.TextChanged, Sub() ShowTotal()
        AddHandler _rejected.TextChanged, Sub() ShowTotal()
        ShowTotal(False)
    End Sub

    ''' <summary>What was saved, for the message: "24 good and 2 rejected".</summary>
    Public ReadOnly Property Recorded As String = ""

    Protected Overrides ReadOnly Property WorkName As String = "Record output"

    Protected Overrides Sub OnShown(e As EventArgs)
        MyBase.OnShown(e)
        _good.FocusText()
    End Sub

    Private Sub ShowTotal(Optional animate As Boolean = True)
        Dim good = ReadPieces(_good), rejected = ReadPieces(_rejected)
        If Not good.HasValue OrElse Not rejected.HasValue Then
            _total.Text = "Type the pieces as numbers."
            Return
        End If
        Dim newGood = _order.GoodQty + good.Value
        Dim difference = _order.PlannedQty - newGood
        _tray.SetProgress(newGood, _order.PlannedQty, animate)
        _total.Text = $"New total: {Display.Plain(newGood)} good, {Display.Plain(_order.RejectedQty + rejected.Value)} rejected. " &
            If(difference > 0, $"{Display.Plain(difference)} still to make.", If(difference = 0, "The plan is reached.", $"That is {Display.Plain(-difference)} more than planned."))
    End Sub

    ' An empty box means zero
    Private Shared Function ReadPieces(box As AppTextBox) As Decimal?
        Return If(box.Text.Trim() = "", 0D, Display.ReadNumber(box.Text))
    End Function

    Protected Overrides Async Function WorkAsync() As Task
        Dim good = ReadPieces(_good), rejected = ReadPieces(_rejected)
        If Not good.HasValue OrElse Not rejected.HasValue Then Throw New BusinessException("Type the pieces as numbers.", Nothing)
        Await _productions.RecordOutputAsync(_order.ProductionId, good.Value, rejected.Value)
        _Recorded = $"{Display.Quantity(good.Value, 0)} good" & If(rejected.Value > 0, $" and {Display.Quantity(rejected.Value, 0)} rejected", "")
    End Function
End Class
