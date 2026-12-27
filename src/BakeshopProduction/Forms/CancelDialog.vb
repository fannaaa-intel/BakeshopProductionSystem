Imports System.Threading.Tasks
Imports System.Windows.Forms

''' <summary>Asks why a production is cancelled. The reason is required.</summary>
Public Class CancelDialog
    Inherits ActionDialog

    Private ReadOnly _productions As ProductionService
    Private ReadOnly _order As ProductionOrder
    Private ReadOnly _reason As New AppTextBox With {.AccessibleName = "Reason", .MaxLength = 255, .Height = Theme.ControlHeight, .Hint = "Why is it cancelled?"}

    Public Sub New(productions As ProductionService, order As ProductionOrder)
        MyBase.New("Cancel " & order.ProductionNo, "Cancel production", ButtonKind.Danger, 460)
        _productions = productions
        _order = order
        AddRow(New Label With {.AutoSize = True, .ForeColor = Theme.Muted, .UseMnemonic = False,
            .Text = $"{order.ProductName}, {order.PlannedText} pieces. " & If(order.StatusCode = "IN_PROGRESS", "The materials set aside for it become available again.", "Stock does not change.")}, 16)
        AddRow(New Label With {.AutoSize = True, .Font = Theme.SmallStrongFont, .Text = "Reason"}, 6)
        AddRow(_reason, 12)
    End Sub

    Protected Overrides ReadOnly Property WorkName As String = "Cancel a production"

    Protected Overrides Function WorkAsync() As Task
        Return _productions.CancelAsync(_order.ProductionId, _reason.Text)
    End Function

    Protected Overrides Sub OnShown(e As EventArgs)
        MyBase.OnShown(e)
        _reason.FocusText()
    End Sub
End Class
