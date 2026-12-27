Imports System.Drawing
Imports System.Threading.Tasks
Imports System.Windows.Forms

''' <summary>Shows what completing does to the stock, then completes with one click (R5, R6).</summary>
Public Class CompleteDialog
    Inherits ActionDialog

    Private ReadOnly _productions As ProductionService
    Private ReadOnly _order As ProductionOrder
    Private ReadOnly _grid As New AppGrid With {.Dock = DockStyle.Fill, .Margin = New Padding(0, 0, 20, 0), .AccessibleName = "Raw materials out"}
    Private ReadOnly _photo As New PhotoBox With {.Height = 72}
    Private ReadOnly _facts As New FactStrip With {.Height = 48}
    Private ReadOnly _content As New TableLayoutPanel With {.ColumnCount = 2, .RowCount = 1}

    Public Sub New(productions As ProductionService, order As ProductionOrder)
        MyBase.New("Complete production", "Complete production", ButtonKind.Primary, 880)
        _productions = productions
        _order = order
        ActionButton.Enabled = False
        SetFooterNote("This cannot be undone.")
        AddRow(New Label With {.AutoSize = True, .ForeColor = Theme.Muted, .UseMnemonic = False, .Text = $"{order.ProductionNo}, {order.ProductName}"}, 14)

        _grid.AddTextColumn(NameOf(MaterialUse.MaterialName), "Raw material", 35)
        _grid.AddTextNumberColumn(NameOf(MaterialUse.OnHandText), "On hand", 18)
        _grid.AddDrawnColumn(NameOf(MaterialUse.Deduct), "Deduct", 18, True)
        _grid.AddTextNumberColumn(NameOf(MaterialUse.AfterText), "After", 18)
        _grid.AddTextColumn(NameOf(MaterialUse.UnitCode), "Unit", 11)
        _grid.HideSelection()
        _grid.Loading = True

        Dim product As New AppPanel With {.Dock = DockStyle.Fill, .BackColor = Theme.Back, .Margin = New Padding(0), .Padding = New Padding(20)}
        _photo.SetPhoto(order.ImageFile, order.ProductName)
        Dim parts As New StackPanel With {.Dock = DockStyle.Fill, .BackColor = Theme.Back}
        parts.AddPart(_photo, 14)
        parts.AddPart(New Label With {.Height = 24, .Font = Theme.BodyStrongFont, .Text = order.ProductName & " in", .UseMnemonic = False, .AutoEllipsis = True}, 0)
        parts.AddPart(New BigNumber("+" & Display.Quantity(order.GoodQty, 0), Theme.GoodText), 10)
        parts.AddPart(_facts, 12)
        parts.AddPart(New Label With {.Height = 24, .ForeColor = Theme.Muted, .Font = Theme.SmallFont,
            .Text = If(order.RejectedQty > 0, $"{Display.Quantity(order.RejectedQty, 0)} rejected, not added", "No rejected pieces")}, 0)
        product.Controls.Add(parts)
        _facts.SetFacts("On hand now", "", "After", "")

        _content.Height = 320
        _content.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 68))
        _content.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 32))
        _content.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
        _content.Controls.Add(_grid, 0, 0)
        _content.Controls.Add(product, 1, 0)
        AddRow(_content, 16)

        Dim made = order.GoodQty + order.RejectedQty
        Dim words = $"Materials are deducted for all **{Display.Quantity(made, 0)} pieces** made" & If(order.RejectedQty > 0, $", including the {Display.Quantity(order.RejectedQty, 0)} rejected.", ".")
        Dim note As New NoteBox()
        If order.GoodQty < order.PlannedQty Then
            note.SetNote(NoteKind.Warning, $"**Good pieces are {Display.Quantity(order.StillToMake, 0)} below the plan** of {order.PlannedText}. {words}")
        Else
            note.SetNote(NoteKind.Info, words)
        End If
        AddRow(note, 12)
    End Sub

    ' On a low screen the table gets shorter and scrolls, so the buttons always stay on the screen
    Private Sub FitTable(rows As Integer)
        Dim wanted = Math.Max(Theme.Px(290), Theme.Px(Theme.HeaderHeight) + Math.Min(10, rows) * Theme.Px(Theme.RowHeight)) + Theme.Px(4)
        Dim room = Screen.FromControl(Me).WorkingArea.Height - Theme.Px(330)
        _content.Height = Math.Min(wanted, room)
        _photo.Visible = room >= Theme.Px(300)
    End Sub

    Protected Overrides ReadOnly Property WorkName As String = "Complete a production"

    Protected Overrides Async Sub OnShown(e As EventArgs)
        MyBase.OnShown(e)
        Try
            Dim preview = Await _productions.GetCompletionAsync(_order.ProductionId)
            If IsDisposed Then Return
            _grid.Loading = False
            FitTable(preview.Materials.Count)
            _grid.SetRows(preview.Materials, Function(m) m.MaterialId, Function(m) "")
            _facts.SetFacts("On hand now", Display.Quantity(preview.ProductOnHand, 0), "After", Display.Quantity(preview.ProductAfter, 0))
            ActionButton.Enabled = True
            ActionButton.Focus()
        Catch ex As Exception
            If IsDisposed Then Return
            _grid.Loading = False
            ShowProblem(AppErrors.MessageFor(ex, "Read what completing will change"))
        End Try
    End Sub

    Protected Overrides Function WorkAsync() As Task
        Return _productions.CompleteAsync(_order.ProductionId)
    End Function
End Class
