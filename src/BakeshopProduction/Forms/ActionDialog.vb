Imports System.Collections.Generic
Imports System.Drawing
Imports System.Linq
Imports System.Threading.Tasks
Imports System.Windows.Forms

''' <summary>A small window that does one thing: "Go back" and one action button, which is off while it works.
''' If a rule is broken, the message shows inside and the window stays open.
''' Made for fast typing: Enter goes to the next box and saves after the last one, Ctrl+S saves at once,
''' and Ctrl+Enter saves and starts the next one where that is possible.</summary>
Public MustInherit Class ActionDialog
    Inherits AppDialog

    ''' <summary>One column. Add the controls of the window here, from top to bottom.</summary>
    Protected ReadOnly Body As New StackPanel With {.Dock = DockStyle.Top, .AutoSize = True, .AutoSizeMode = AutoSizeMode.GrowAndShrink, .Padding = New Padding(0, 8, 0, 0), .TabIndex = 0}
    Protected ReadOnly ActionButton As New AppButton With {.Dock = DockStyle.Right, .AutoSize = True, .TabIndex = 1}

    Private ReadOnly _problem As New NoteBox With {.Visible = False}
    Private ReadOnly _footer As New Panel With {.Dock = DockStyle.Bottom, .Height = 36, .TabIndex = 1}
    Private ReadOnly _back As New AppButton With {.Text = "Go back", .Dock = DockStyle.Right, .AutoSize = True, .TabIndex = 0}
    Private ReadOnly _footerNote As New Label With {.Dock = DockStyle.Fill, .TextAlign = ContentAlignment.MiddleLeft, .Font = Theme.SmallFont, .ForeColor = Theme.Muted}
    Private ReadOnly _another As New AppButton With {.Dock = DockStyle.Right, .AutoSize = True, .Visible = False, .TabIndex = 2}
    Private ReadOnly _anotherGap As New Panel With {.Dock = DockStyle.Right, .Width = 12, .Visible = False}
    Private _canAddAnother As Boolean
    Private _isWorking As Boolean

    ''' <summary>How many were saved while the window was open.</summary>
    Public ReadOnly Property SavedCount As Integer

    Protected Sub New(title As String, actionText As String, kind As ButtonKind, width As Integer)
        ClientSize = New Size(width, 300)
        ActionButton.Text = actionText
        ActionButton.Kind = kind
        _footer.Controls.Add(_footerNote)
        _footer.Controls.Add(_back)
        _footer.Controls.Add(New Panel With {.Dock = DockStyle.Right, .Width = 12})
        _footer.Controls.Add(_another)
        _footer.Controls.Add(_anotherGap)
        _footer.Controls.Add(ActionButton)
        Controls.Add(Body)
        Controls.Add(_footer)
        AddTitle(title)
        AcceptButton = ActionButton
        AddHandler _back.Click, Sub() Close()
        AddHandler ActionButton.Click, Async Sub() Await RunAsync(False)
        AddHandler _another.Click, Async Sub() Await RunAsync(True)
        AddHandler Body.SizeChanged, Sub() FitHeightLater()
    End Sub

    ''' <summary>Saves. An error keeps the window open.</summary>
    Protected MustOverride Function WorkAsync() As Task

    ''' <summary>What goes in the log if it fails.</summary>
    Protected MustOverride ReadOnly Property WorkName As String

    ''' <summary>Adds a second button that saves and keeps the window open for the next one.</summary>
    Protected Sub AllowAnother(text As String)
        _canAddAnother = True
        _another.Text = text
        _another.Visible = True
        _anotherGap.Visible = True
    End Sub

    ''' <summary>Empties the boxes for the next one. Returns what was saved, in words.</summary>
    Protected Overridable Function StartAgain() As String
        Return ""
    End Function

    Protected Sub ShowProblem(message As String)
        _problem.SetNote(NoteKind.Bad, message)
        FitHeightLater()
    End Sub

    ''' <summary>A short text beside the buttons.</summary>
    Protected Sub SetFooterNote(text As String)
        _footerNote.Text = text
    End Sub

    ''' <summary>Adds a small title with its box below it.</summary>
    Protected Sub AddField(title As String, box As Control, Optional gapBelow As Integer = 14)
        AddRow(New Label With {.AutoSize = True, .Font = Theme.SmallStrongFont, .Text = title, .UseMnemonic = False}, 6)
        box.AccessibleName = title
        box.Height = Theme.ControlHeight
        AddRow(box, gapBelow)
    End Sub

    ''' <summary>Two boxes beside each other, each with its title above it.</summary>
    Protected Sub AddPair(firstTitle As String, first As Control, secondTitle As String, second As Control)
        Dim table As New TableLayoutPanel With {.ColumnCount = 2, .RowCount = 2, .Height = 24 + Theme.ControlHeight}
        table.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 50))
        table.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 50))
        table.RowStyles.Add(New RowStyle(SizeType.Absolute, 24))
        table.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
        table.Controls.Add(New Label With {.AutoSize = True, .Font = Theme.SmallStrongFont, .Text = firstTitle, .UseMnemonic = False, .Margin = New Padding(0)}, 0, 0)
        table.Controls.Add(New Label With {.AutoSize = True, .Font = Theme.SmallStrongFont, .Text = secondTitle, .UseMnemonic = False, .Margin = New Padding(8, 0, 0, 0)}, 1, 0)
        first.AccessibleName = firstTitle
        second.AccessibleName = secondTitle
        first.Dock = DockStyle.Fill
        second.Dock = DockStyle.Fill
        first.Margin = New Padding(3, 0, 8, 0)
        second.Margin = New Padding(11, 0, 0, 0)
        table.Controls.Add(first, 0, 1)
        table.Controls.Add(second, 1, 1)
        AddRow(table, 14)
        table.Margin = New Padding(0, 0, 0, 14)
    End Sub

    ''' <summary>Grey words that explain the window.</summary>
    Protected Sub AddWords(text As String)
        AddRow(New Label With {.AutoSize = True, .ForeColor = Theme.Muted, .UseMnemonic = False, .Text = text}, 16)
    End Sub

    ''' <summary>There is nothing to go back to: only the action button stays.</summary>
    Protected Sub HideBack()
        _back.Visible = False
    End Sub

    ''' <summary>Adds one control below the others, as wide as the window.</summary>
    Protected Sub AddRow(control As Control, gapBelow As Integer)
        Body.AddPart(control, gapBelow)
    End Sub

    Private Async Function RunAsync(startsAgain As Boolean) As Task
        If _isWorking Then Return
        _isWorking = True
        ShowProblem("")
        Dim pressed = If(startsAgain, _another, ActionButton)
        Dim other = If(startsAgain, ActionButton, _another)
        pressed.Working = True
        other.Enabled = False
        _back.Enabled = False
        Dim problem = ""
        Try
            Await WorkAsync()
        Catch ex As Exception
            problem = AppErrors.MessageFor(ex, WorkName)
        End Try
        If IsDisposed Then Return
        _isWorking = False
        pressed.Working = False
        other.Enabled = True
        _back.Enabled = True
        If problem <> "" Then
            ShowProblem(problem)
            Return
        End If
        _SavedCount += 1
        If startsAgain Then
            _problem.SetNote(NoteKind.Good, $"**{StartAgain()}** Type the next one, or go back.")
            FitHeightLater()
        Else
            DialogResult = DialogResult.OK
        End If
    End Function

    ' ---------- Keyboard ----------

    Protected Overrides Function ProcessCmdKey(ByRef msg As Message, keyData As Keys) As Boolean
        Select Case keyData
            Case Keys.Enter
                If GoToNextBox() Then Return True
            Case Keys.Control Or Keys.S
                ActionButton.PerformClick()
                Return True
            Case Keys.Control Or Keys.Enter
                If _canAddAnother Then _another.PerformClick() Else ActionButton.PerformClick()
                Return True
        End Select
        Return MyBase.ProcessCmdKey(msg, keyData)
    End Function

    ' False if the cursor is not in a box, or a list is open: then Enter does what it always does
    Private Function GoToNextBox() As Boolean
        Dim boxes = BoxesIn(Body).ToList()
        Dim now = boxes.FindIndex(Function(b) b.ContainsFocus)
        If now < 0 Then Return False
        Dim list = TryCast(boxes(now), AppComboBox)
        If list IsNot Nothing AndAlso list.IsOpen Then Return False
        Dim following = boxes.Skip(now + 1).FirstOrDefault(Function(b) b.Enabled AndAlso b.Visible)
        Dim words = TryCast(following, AppTextBox)
        If following Is Nothing Then
            ActionButton.PerformClick()
        ElseIf words IsNot Nothing Then
            words.FocusText()
        Else
            following.SelectNextControl(Nothing, True, True, True, False)
        End If
        Return True
    End Function

    Private Shared Iterator Function BoxesIn(parent As Control) As IEnumerable(Of Control)
        For Each part As Control In parent.Controls
            If TypeOf part Is AppTextBox OrElse TypeOf part Is AppComboBox OrElse TypeOf part Is AppDateBox Then
                Yield part
            Else
                For Each inner In BoxesIn(part)
                    Yield inner
                Next
            End If
        Next
    End Function

    ' The message comes last, below what the window itself added
    Protected Overrides Sub OnLoad(e As EventArgs)
        AddRow(_problem, 12)
        MyBase.OnLoad(e)
        ' The window has its real size only now
        If _footerNote.Text = "" AndAlso ClientSize.Width >= Theme.Px(600) AndAlso BoxesIn(Body).Count() > 1 Then SetFooterNote("Enter: next box" & Environment.NewLine & "Ctrl+S: save")
    End Sub

    Protected Overrides Sub OnShown(e As EventArgs)
        MyBase.OnShown(e)
        FitHeight()
    End Sub

    ' While it saves, the window waits for the answer
    Protected Overrides Sub OnFormClosing(e As FormClosingEventArgs)
        If _isWorking AndAlso e.CloseReason = CloseReason.UserClosing Then e.Cancel = True
        ' Closed after "save and add another": something was saved
        If SavedCount > 0 Then DialogResult = DialogResult.OK
        MyBase.OnFormClosing(e)
    End Sub

    ' Not in the middle of placing the parts: then the buttons would stay at their old place
    Private Sub FitHeightLater()
        If IsHandleCreated Then BeginInvoke(New Action(AddressOf FitHeight))
    End Sub

    Private Sub FitHeight()
        If Not IsHandleCreated Then Return
        Dim wanted = Padding.Vertical + Theme.Px(44) + Body.Height + Theme.Px(12) + _footer.Height
        If ClientSize.Height = wanted Then Return
        Dim middle = Top + Height \ 2
        ClientSize = New Size(ClientSize.Width, wanted)
        Top = Math.Max(Screen.FromControl(Me).WorkingArea.Top, middle - Height \ 2)
    End Sub
End Class
