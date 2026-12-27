Imports System.Drawing
Imports System.Threading.Tasks
Imports System.Windows.Forms

''' <summary>A small window that does one thing: "Go back" and one action button, which is off while it works.
''' If a rule is broken, the message shows inside and the window stays open.</summary>
Public MustInherit Class ActionDialog
    Inherits AppDialog

    ''' <summary>One column. Add the controls of the window here, from top to bottom.</summary>
    Protected ReadOnly Body As New StackPanel With {.Dock = DockStyle.Top, .AutoSize = True, .AutoSizeMode = AutoSizeMode.GrowAndShrink, .TabIndex = 0}
    Protected ReadOnly ActionButton As New AppButton With {.Dock = DockStyle.Right, .AutoSize = True, .TabIndex = 1}

    Private ReadOnly _problem As New NoteBox With {.Visible = False}
    Private ReadOnly _footer As New Panel With {.Dock = DockStyle.Bottom, .Height = 36, .TabIndex = 1}
    Private ReadOnly _back As New AppButton With {.Text = "Go back", .Dock = DockStyle.Right, .AutoSize = True, .TabIndex = 0}
    Private ReadOnly _footerNote As New Label With {.Dock = DockStyle.Fill, .TextAlign = ContentAlignment.MiddleLeft, .Font = Theme.SmallFont, .ForeColor = Theme.Muted}

    Protected Sub New(title As String, actionText As String, kind As ButtonKind, width As Integer)
        ClientSize = New Size(width, 300)
        ActionButton.Text = actionText
        ActionButton.Kind = kind
        _footer.Controls.Add(_footerNote)
        _footer.Controls.Add(_back)
        _footer.Controls.Add(New Panel With {.Dock = DockStyle.Right, .Width = 12})
        _footer.Controls.Add(ActionButton)
        Controls.Add(Body)
        Controls.Add(_footer)
        AddTitle(title)
        AcceptButton = ActionButton
        AddHandler _back.Click, Sub() Close()
        AddHandler ActionButton.Click, AddressOf OnAction
        AddHandler Body.SizeChanged, Sub() FitHeightLater()
    End Sub

    ''' <summary>Saves. An error keeps the window open.</summary>
    Protected MustOverride Function WorkAsync() As Task

    ''' <summary>What goes in the log if it fails.</summary>
    Protected MustOverride ReadOnly Property WorkName As String

    Protected Sub ShowProblem(message As String)
        _problem.SetNote(NoteKind.Bad, message)
        FitHeightLater()
    End Sub

    ''' <summary>A short text beside the buttons.</summary>
    Protected Sub SetFooterNote(text As String)
        _footerNote.Text = text
    End Sub

    ''' <summary>Adds one control below the others, as wide as the window.</summary>
    Protected Sub AddRow(control As Control, gapBelow As Integer)
        Body.AddPart(control, gapBelow)
    End Sub

    Private Async Sub OnAction(sender As Object, e As EventArgs)
        If ActionButton.Working Then Return
        ShowProblem("")
        ActionButton.Working = True
        _back.Enabled = False
        Dim problem = ""
        Try
            Await WorkAsync()
        Catch ex As Exception
            problem = AppErrors.MessageFor(ex, WorkName)
        End Try
        If IsDisposed Then Return
        ActionButton.Working = False
        _back.Enabled = True
        If problem = "" Then
            DialogResult = DialogResult.OK
        Else
            ShowProblem(problem)
        End If
    End Sub

    ' The message comes last, below what the window itself added
    Protected Overrides Sub OnLoad(e As EventArgs)
        AddRow(_problem, 12)
        MyBase.OnLoad(e)
    End Sub

    Protected Overrides Sub OnShown(e As EventArgs)
        MyBase.OnShown(e)
        FitHeight()
    End Sub

    ' While it saves, the window waits for the answer
    Protected Overrides Sub OnFormClosing(e As FormClosingEventArgs)
        If ActionButton.Working AndAlso e.CloseReason = CloseReason.UserClosing Then e.Cancel = True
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
