Imports System.Threading.Tasks

''' <summary>Asks before something that cannot be taken back. Can ask for a reason, or for a word to type.</summary>
Public Class AskDialog
    Inherits ActionDialog

    Private ReadOnly _work As Func(Of String, Task)
    Private ReadOnly _workName As String
    Private ReadOnly _box As AppTextBox
    Private _word As String = ""

    ''' <summary>The work gets the typed reason, or an empty text.</summary>
    Public Sub New(title As String, words As String, actionText As String, kind As ButtonKind, workName As String, work As Func(Of String, Task),
                   Optional boxTitle As String = "", Optional boxHint As String = "")
        MyBase.New(title, actionText, kind, 460)
        _work = work
        _workName = workName
        AddWords(words)
        If boxTitle <> "" Then
            _box = New AppTextBox With {.MaxLength = 255, .Hint = boxHint}
            AddField(boxTitle, _box)
        End If
    End Sub

    ''' <summary>The box must hold exactly this word.</summary>
    Public Sub MustType(word As String)
        _word = word
    End Sub

    Protected Overrides ReadOnly Property WorkName As String
        Get
            Return _workName
        End Get
    End Property

    Protected Overrides Function WorkAsync() As Task
        Dim typed = If(_box Is Nothing, "", _box.Text.Trim())
        If _word <> "" AndAlso Not String.Equals(typed, _word, StringComparison.OrdinalIgnoreCase) Then Throw New BusinessException($"Type {_word} to go on.", Nothing)
        Return _work(typed)
    End Function

    Protected Overrides Sub OnShown(e As EventArgs)
        MyBase.OnShown(e)
        If _box IsNot Nothing Then _box.FocusText()
    End Sub
End Class

''' <summary>Says something important that has to be read, with one button.</summary>
Public Class TellDialog
    Inherits ActionDialog

    Public Sub New(title As String, words As String, actionText As String)
        MyBase.New(title, actionText, ButtonKind.Primary, 460)
        AddWords(words)
        HideBack()
    End Sub

    Protected Overrides ReadOnly Property WorkName As String = "Close a message"

    Protected Overrides Function WorkAsync() As Task
        Return Task.CompletedTask
    End Function
End Class
