Imports System.Drawing
Imports System.Threading.Tasks
Imports System.Windows.Forms

''' <summary>The name and address of the shop (R13). The name shows in the side menu and on the reports.</summary>
Public Class CompanyPage
    Inherits AppPage

    Private ReadOnly _settings As SettingsService
    Private ReadOnly _shopName As New AppTextBox With {.AccessibleName = "Shop name", .MaxLength = 60}
    Private ReadOnly _address As New AppTextBox With {.AccessibleName = "Address", .MaxLength = 200}
    Private ReadOnly _contact As New AppTextBox With {.AccessibleName = "Contact number", .MaxLength = 40}
    Private ReadOnly _email As New AppTextBox With {.AccessibleName = "Email", .MaxLength = 100}
    Private ReadOnly _note As New NoteBox With {.Visible = False}
    Private ReadOnly _save As New AppButton With {.Text = "Save", .Kind = ButtonKind.Primary, .AutoSize = True, .Dock = DockStyle.Left, .Enabled = False}
    Private _loaded As CompanyInfo

    Public Sub New(settings As SettingsService)
        _settings = settings
        Title = "Company information"
        SuspendLayout()
        Padding = New Padding(24, 20, 24, 20)
        Dim card As New AppPanel With {.Dock = DockStyle.Left, .Width = 560, .Padding = New Padding(24, 20, 24, 20)}
        Dim stack As New StackPanel With {.Dock = DockStyle.Fill}
        AddField(stack, "Shop name", _shopName)
        AddField(stack, "Address", _address)
        AddField(stack, "Contact number", _contact)
        AddField(stack, "Email", _email)
        Dim buttons As New Panel With {.Height = Theme.ControlHeight}
        buttons.Controls.Add(_save)
        stack.AddPart(buttons, 14)
        stack.AddPart(_note, 0)
        ' The last part gets the height that is left over, so that is an empty one
        stack.AddPart(New Panel With {.Height = 0}, 0)
        card.Controls.Add(stack)
        Controls.Add(card)
        ResumeLayout(True)
        AddHandler _save.Click, AddressOf OnSave
    End Sub

    Private Shared Sub AddField(stack As StackPanel, title As String, box As AppTextBox)
        stack.AddPart(New Label With {.Height = 22, .Font = Theme.SmallStrongFont, .Text = title}, 2)
        box.Height = Theme.ControlHeight
        stack.AddPart(box, 14)
    End Sub

    Public Overrides Sub Open(request As PageRequest)
        ' Read again next time, so words typed but not saved do not stay
        _loaded = Nothing
        _shopName.FocusText()
    End Sub

    Public Overrides Sub SaveNow()
        _save.PerformClick()
    End Sub

    ' The refresh every 30 seconds must not write over what somebody types
    Protected Overrides Async Function LoadAsync() As Task
        If IsTyping OrElse _save.Working Then Return
        Dim company = Await _settings.GetCompanyAsync()
        If IsDisposed OrElse IsTyping OrElse _save.Working Then Return
        Dim isFirst = _loaded Is Nothing
        _loaded = company
        SetText(_shopName, company.ShopName)
        SetText(_address, company.Address)
        SetText(_contact, company.ContactNo)
        SetText(_email, company.Email)
        _save.Enabled = True
        If isFirst Then _note.SetNote(NoteKind.Info, "")
    End Function

    ''' <summary>Something in the boxes is not saved yet.</summary>
    Private ReadOnly Property IsTyping As Boolean
        Get
            Return _loaded IsNot Nothing AndAlso (_shopName.Text <> _loaded.ShopName OrElse _address.Text <> _loaded.Address OrElse
                _contact.Text <> _loaded.ContactNo OrElse _email.Text <> _loaded.Email)
        End Get
    End Property

    ' Writing the same words again would move the cursor to the start
    Private Shared Sub SetText(box As AppTextBox, words As String)
        If box.Text <> words Then box.Text = words
    End Sub

    Protected Overrides Sub ShowLoadFailed(message As String)
        _note.SetNote(NoteKind.Bad, message)
    End Sub

    Private Async Sub OnSave(sender As Object, e As EventArgs)
        If _save.Working Then Return
        _save.Working = True
        _note.SetNote(NoteKind.Bad, "")
        Try
            Dim typed As New CompanyInfo With {.ShopName = _shopName.Text, .Address = _address.Text, .ContactNo = _contact.Text, .Email = _email.Text}
            Await _settings.SaveCompanyAsync(typed)
            If IsDisposed Then Return
            _loaded = typed
            _save.Working = False
            Toast.Show(Me, ToastKind.Success, "Company information saved")
            TellDataChanged()
        Catch ex As Exception
            Dim message = AppErrors.MessageFor(ex, "Save the company information")
            If Not IsDisposed Then _note.SetNote(NoteKind.Bad, message)
        Finally
            If Not IsDisposed Then _save.Working = False
        End Try
    End Sub
End Class
