Imports System.Collections.Generic
Imports System.Drawing
Imports System.Linq
Imports System.Windows.Forms

''' <summary>A button in SideDetails and what it does.</summary>
Public Class SideAction
    Public ReadOnly Property Text As String
    Public ReadOnly Property Kind As ButtonKind
    Public ReadOnly Property Run As Action
    ''' <summary>False: the button is there, but it cannot be used now.</summary>
    Public ReadOnly Property CanRun As Boolean

    Public Sub New(text As String, kind As ButtonKind, run As Action, Optional canRun As Boolean = True)
        Me.Text = text
        Me.Kind = kind
        Me.Run = run
        Me.CanRun = canRun
    End Sub
End Class

''' <summary>The panel beside a list: photo and name, status, figures, steps, a few lines, a note, and up to four buttons.</summary>
Public Class SideDetails
    Inherits AppPanel

    Private ReadOnly _stack As New StackPanel()
    Private ReadOnly _scroll As New ScrollHolder(_stack)
    Private ReadOnly _photo As New PhotoBox With {.Dock = DockStyle.Left, .Width = 64}
    Private ReadOnly _title As New Label With {.Dock = DockStyle.Top, .Height = 28, .Font = Theme.PanelTitleFont, .UseMnemonic = False, .AutoEllipsis = True, .TextAlign = ContentAlignment.BottomLeft}
    Private ReadOnly _under As New Label With {.Dock = DockStyle.Top, .Height = 22, .Font = Theme.SmallFont, .ForeColor = Theme.Muted, .UseMnemonic = False, .AutoEllipsis = True}
    Private ReadOnly _pill As New StatusPill With {.Top = 14}
    Private ReadOnly _facts As New FactStrip With {.Height = 48}
    Private ReadOnly _steps As New StatusSteps()
    Private ReadOnly _lines As New Label With {.Font = Theme.SmallFont, .ForeColor = Theme.Text, .UseMnemonic = False}
    Private ReadOnly _note As New NoteBox With {.Visible = False}
    Private ReadOnly _problem As New NoteBox With {.Dock = DockStyle.Bottom, .Visible = False}
    Private ReadOnly _gap As New Panel With {.Dock = DockStyle.Bottom, .Height = 12}
    Private ReadOnly _buttons As New TableLayoutPanel With {.Dock = DockStyle.Bottom, .ColumnCount = 2, .RowCount = 2}
    Private ReadOnly _all As AppButton() = Enumerable.Range(0, 4).Select(Function(i) New AppButton With {.Dock = DockStyle.Fill, .Margin = New Padding(0)}).ToArray()

    Private _isWorking As Boolean

    Public Sub New()
        AccessibleName = "Details"
        Dim head As New Panel With {.Height = 64}
        Dim words As New Panel With {.Dock = DockStyle.Fill, .Padding = New Padding(14, 4, 0, 0)}
        words.Controls.Add(_under)
        words.Controls.Add(_title)
        head.Controls.Add(words)
        head.Controls.Add(_photo)
        Dim state As New Panel With {.Height = 50}
        state.Controls.Add(_pill)
        _stack.AddPart(head, 0)
        _stack.AddPart(state, 0)
        _stack.AddPart(_facts, 10)
        _stack.AddPart(_steps, 10)
        _stack.AddPart(_lines, 12)
        _stack.AddPart(_note, 0)

        _buttons.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 50))
        _buttons.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 50))
        _buttons.RowStyles.Add(New RowStyle(SizeType.Percent, 50))
        _buttons.RowStyles.Add(New RowStyle(SizeType.Percent, 50))
        For Each button In _all
            AddHandler button.Click, Sub() DirectCast(button.Tag, SideAction).Run.Invoke()
            _buttons.Controls.Add(button)
        Next
        Controls.Add(_scroll)
        Controls.Add(_problem)
        Controls.Add(_gap)
        Controls.Add(_buttons)
        Clear()
    End Sub

    ''' <summary>Nothing is chosen.</summary>
    Public Sub Clear()
        _stack.Visible = False
        ShowProblem("")
        SetActions()
    End Sub

    ''' <summary>Starts with the name. The other parts stay hidden until they are filled.</summary>
    Public Sub ShowHead(imageFile As String, title As String, under As String, status As StatusValue)
        ' The same row is shown again every 30 seconds, and then it must not jump
        If _title.Text <> title OrElse _under.Text <> under Then _scroll.GoToTop()
        _photo.SetPhoto(imageFile, title)
        _title.Text = title
        _under.Text = under
        _pill.SetStatus(status.Code, status.Name)
        _facts.Visible = False
        _steps.Visible = False
        _lines.Visible = False
        _note.SetNote(NoteKind.Info, "")
        _stack.Visible = True
    End Sub

    ''' <summary>Word, number, word, number, and so on.</summary>
    Public Sub ShowFacts(ParamArray wordsAndNumbers As String())
        _facts.SetFacts(wordsAndNumbers)
        _facts.Visible = True
    End Sub

    Public Sub ShowSteps(steps As IEnumerable(Of StatusStep))
        _steps.SetSteps(steps)
        _steps.Visible = True
    End Sub

    ''' <summary>One line each. Empty ones are left out.</summary>
    Public Sub ShowLines(ParamArray lines As String())
        _lines.Text = String.Join(Environment.NewLine, lines.Where(Function(l) l <> ""))
        _lines.Visible = _lines.Text <> ""
        FitLines()
    End Sub

    Public Sub ShowNote(kind As NoteKind, text As String)
        _note.SetNote(kind, text)
    End Sub

    ''' <summary>A message above the buttons.</summary>
    Public Sub ShowProblem(message As String)
        _problem.SetNote(NoteKind.Bad, message)
    End Sub

    ''' <summary>The first one gets the whole width and the next two share a row. Four make two rows of two.</summary>
    Public Sub SetActions(ParamArray actions As SideAction())
        _buttons.SuspendLayout()
        For i = 0 To _all.Length - 1
            _all(i).Visible = i < actions.Length
            If i >= actions.Length Then Continue For
            _all(i).Tag = actions(i)
            _all(i).Text = actions(i).Text
            _all(i).Kind = actions(i).Kind
            _all(i).Enabled = actions(i).CanRun AndAlso (i = 0 OrElse Not _isWorking)
        Next
        Dim rows = If(actions.Length > 1, 2, 1)
        _buttons.RowStyles(1).Height = If(rows = 2, 50, 0)
        Dim four = actions.Length = 4
        _buttons.SetColumnSpan(_all(0), If(four, 1, 2))
        _buttons.SetColumnSpan(_all(1), If(actions.Length >= 3, 1, 2))
        _buttons.SetCellPosition(_all(0), New TableLayoutPanelCellPosition(0, 0))
        _buttons.SetCellPosition(_all(1), If(four, New TableLayoutPanelCellPosition(1, 0), New TableLayoutPanelCellPosition(0, 1)))
        _buttons.SetCellPosition(_all(2), If(four, New TableLayoutPanelCellPosition(0, 1), New TableLayoutPanelCellPosition(1, 1)))
        _buttons.SetCellPosition(_all(3), New TableLayoutPanelCellPosition(1, 1))
        ' 8 pixels between the buttons, half of them from each side, so all have the same size
        Dim half = Theme.Px(4)
        _all(0).Margin = New Padding(0, 0, If(four, half, 0), If(rows = 2, half, 0))
        _all(1).Margin = If(four, New Padding(half, 0, 0, half), New Padding(0, half, If(actions.Length = 3, half, 0), 0))
        _all(2).Margin = If(four, New Padding(0, half, half, 0), New Padding(half, half, 0, 0))
        _all(3).Margin = New Padding(half, half, 0, 0)
        _buttons.Height = If(actions.Length = 0, 0, Theme.Px(If(rows = 2, 80, Theme.ControlHeight)))
        _buttons.Visible = actions.Length > 0
        _buttons.ResumeLayout(True)
    End Sub

    ''' <summary>True while an action waits for its answer: all buttons are off.</summary>
    Public WriteOnly Property Working As Boolean
        Set(value As Boolean)
            _isWorking = value
            _all(0).Working = value
            For Each button In _all
                Dim action = TryCast(button.Tag, SideAction)
                Dim canRun = action Is Nothing OrElse action.CanRun
                ' The first one shows that it works, so it is not grey then
                button.Enabled = canRun AndAlso (Not value OrElse button Is _all(0))
            Next
        End Set
    End Property

    Protected Overrides Sub OnSizeChanged(e As EventArgs)
        MyBase.OnSizeChanged(e)
        If _lines IsNot Nothing Then FitLines()
    End Sub

    Private Sub FitLines()
        If _lines.Text = "" Then Return
        _lines.Height = TextRenderer.MeasureText(_lines.Text, _lines.Font, New Size(Math.Max(50, ClientSize.Width - Padding.Horizontal - Theme.Px(6)), 0), TextFormatFlags.WordBreak).Height + Theme.Px(4)
    End Sub
End Class
