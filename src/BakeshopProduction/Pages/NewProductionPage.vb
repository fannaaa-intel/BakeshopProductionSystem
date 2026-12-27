Imports System.Collections.Generic
Imports System.Drawing
Imports System.Linq
Imports System.Threading.Tasks
Imports System.Windows.Forms

''' <summary>Plan a production: product, pieces, date, and a material check that follows the typing (R2).</summary>
Public Class NewProductionPage
    Inherits AppPage

    Private ReadOnly _productions As ProductionService
    Private ReadOnly _boms As BomService
    Private ReadOnly _products As New ProductListBox With {.Dock = DockStyle.Fill, .AccessibleName = "Finished products"}
    Private ReadOnly _less As New AppButton With {.Dock = DockStyle.Left, .Width = 36, .Icon = Icons.Subtract, .IsQuiet = True, .AccessibleName = "One batch less"}
    Private ReadOnly _more As New AppButton With {.Dock = DockStyle.Right, .Width = 36, .Icon = Icons.Add, .IsQuiet = True, .AccessibleName = "One batch more"}
    Private ReadOnly _pieces As New AppTextBox With {.Dock = DockStyle.Fill, .AccessibleName = "Pieces to make", .MaxLength = 9}
    Private ReadOnly _date As New AppDateBox With {.Dock = DockStyle.Fill, .AccessibleName = "Scheduled date"}
    Private ReadOnly _remarks As New AppTextBox With {.Dock = DockStyle.Fill, .AccessibleName = "Remarks", .MaxLength = 255, .Hint = "Optional"}
    Private ReadOnly _batches As New Label With {.Dock = DockStyle.Fill, .Font = Theme.SmallFont, .ForeColor = Theme.Muted, .Margin = New Padding(0, 6, 0, 0)}
    Private ReadOnly _grid As New AppGrid With {.Dock = DockStyle.Fill, .AccessibleName = "Material check"}
    Private ReadOnly _note As New NoteBox With {.Dock = DockStyle.Fill}
    Private ReadOnly _save As New AppButton With {.Text = "Save as planned", .Kind = ButtonKind.Primary, .AutoSize = True, .Dock = DockStyle.Right}
    Private ReadOnly _backButton As New AppButton With {.Text = "Back to list", .AutoSize = True, .Dock = DockStyle.Right}
    Private ReadOnly _typing As New Timer With {.Interval = 200}

    Private _recipes As New List(Of ProductRecipe)
    Private _wantedId As Integer
    Private _isFilling As Boolean

    Public Sub New(productions As ProductionService, boms As BomService)
        _productions = productions
        _boms = boms
        Title = "New production"
        SuspendLayout()
        Padding = New Padding(24, 20, 24, 20)

        Dim columns As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 2, .RowCount = 1}
        columns.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 280))
        columns.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        columns.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
        Dim left As New AppPanel With {.Dock = DockStyle.Fill, .Margin = New Padding(0, 0, 16, 0), .Padding = New Padding(12)}
        left.Controls.Add(_products)
        left.Controls.Add(New Label With {.Dock = DockStyle.Top, .Height = 34, .Text = "What will you bake?", .Font = Theme.BodyStrongFont, .Padding = New Padding(6, 4, 0, 0)})

        Dim right As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 1, .RowCount = 4, .Margin = New Padding(0)}
        right.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        right.RowStyles.Add(New RowStyle(SizeType.Absolute, 126))
        right.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
        right.RowStyles.Add(New RowStyle(SizeType.AutoSize))
        right.RowStyles.Add(New RowStyle(SizeType.Absolute, 36))

        Dim form As New AppPanel With {.Dock = DockStyle.Fill, .Margin = New Padding(0, 0, 0, 16), .Padding = New Padding(16, 12, 16, 10)}
        Dim fields As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 5, .RowCount = 3}
        For Each columnWidth In {200, 20, 170, 20}
            fields.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, columnWidth))
        Next
        fields.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        fields.RowStyles.Add(New RowStyle(SizeType.Absolute, 24))
        fields.RowStyles.Add(New RowStyle(SizeType.Absolute, 36))
        fields.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
        fields.Controls.Add(FieldLabel("Pieces to make"), 0, 0)
        fields.Controls.Add(FieldLabel("Scheduled date"), 2, 0)
        fields.Controls.Add(FieldLabel("Remarks"), 4, 0)
        Dim amount As New Panel With {.Dock = DockStyle.Fill, .Margin = New Padding(0)}
        amount.Controls.Add(_pieces)
        amount.Controls.Add(_less)
        amount.Controls.Add(_more)
        _date.Margin = New Padding(0)
        _remarks.Margin = New Padding(0)
        fields.Controls.Add(amount, 0, 1)
        fields.Controls.Add(_date, 2, 1)
        fields.Controls.Add(_remarks, 4, 1)
        fields.Controls.Add(_batches, 0, 2)
        fields.SetColumnSpan(_batches, 5)
        form.Controls.Add(fields)

        _grid.AddTextColumn(NameOf(MaterialCheck.MaterialName), "Raw material", 26)
        _grid.AddTextNumberColumn(NameOf(MaterialCheck.PerBatchText), "Per batch", 14)
        _grid.AddTextNumberColumn(NameOf(MaterialCheck.NeededText), "Needed", 14)
        _grid.AddTextNumberColumn(NameOf(MaterialCheck.AvailableText), "Available", 14)
        _grid.AddTextColumn(NameOf(MaterialCheck.UnitCode), "Unit", 9)
        _grid.AddDrawnColumn(NameOf(MaterialCheck.Check), "Check", 20)
        _grid.HideSelection()
        _grid.Margin = New Padding(0, 0, 0, 16)
        _note.Margin = New Padding(0, 0, 0, 12)
        Dim buttons As New Panel With {.Dock = DockStyle.Fill, .Margin = New Padding(0)}
        buttons.Controls.Add(_backButton)
        buttons.Controls.Add(New Panel With {.Dock = DockStyle.Right, .Width = 12})
        buttons.Controls.Add(_save)
        right.Controls.Add(form, 0, 0)
        right.Controls.Add(_grid, 0, 1)
        right.Controls.Add(_note, 0, 2)
        right.Controls.Add(buttons, 0, 3)
        columns.Controls.Add(left, 0, 0)
        columns.Controls.Add(right, 1, 0)
        Controls.Add(columns)
        ResumeLayout(True)

        _grid.Loading = True
        AddHandler _products.SelectedIndexChanged, Sub() If Not _isFilling Then OnProductChosen()
        AddHandler _pieces.TextChanged,
            Sub()
                _typing.Stop()
                _typing.Start()
            End Sub
        AddHandler _pieces.KeyDown, AddressOf OnPiecesKey
        AddHandler _typing.Tick,
            Async Sub()
                _typing.Stop()
                Await RefreshAsync()
            End Sub
        AddHandler _less.Click, Sub() ChangeBatches(-1)
        AddHandler _more.Click, Sub() ChangeBatches(1)
        AddHandler _save.Click, AddressOf OnSave
        AddHandler _backButton.Click, Sub() RequestOpen(New PageRequest With {.Page = PageName.Productions})
        AddHandler _grid.EmptyActionClick, Async Sub() Await RefreshAsync()
    End Sub

    Private Shared Function FieldLabel(text As String) As Label
        Return New Label With {.Text = text, .Font = Theme.SmallStrongFont, .AutoSize = True, .Margin = New Padding(0)}
    End Function

    Private ReadOnly Property Chosen As ProductRecipe
        Get
            Return TryCast(_products.SelectedItem, ProductRecipe)
        End Get
    End Property

    Public Overrides Sub Open(request As PageRequest)
        _date.SetFirstDay(Date.Today)
        If request.ProductId <> 0 Then
            _wantedId = request.ProductId
            Dim index = _products.Items.Cast(Of ProductRecipe)().ToList().FindIndex(Function(p) p.ProductId = _wantedId)
            If index >= 0 Then _products.SelectedIndex = index
        End If
        _pieces.FocusText()
    End Sub

    ' ---------- Input ----------

    ' One batch is the usual start
    Private Sub OnProductChosen()
        If Chosen Is Nothing Then Return
        _wantedId = Chosen.ProductId
        _pieces.Text = Display.Plain(Chosen.BatchSize)
    End Sub

    ''' <summary>The typed number, or Nothing if it is not a number.</summary>
    Private Function ReadPieces() As Decimal?
        Return Display.ReadNumber(_pieces.Text)
    End Function

    ' Goes to the next full batch
    Private Sub ChangeBatches(change As Integer)
        If Chosen Is Nothing Then Return
        Dim size = Chosen.BatchSize
        Dim now = ReadPieces().GetValueOrDefault() / size
        Dim wanted = If(change > 0, Math.Floor(now) + 1, Math.Ceiling(now) - 1)
        _pieces.Text = Display.Plain(Math.Max(1, wanted) * size)
    End Sub

    Private Sub OnPiecesKey(sender As Object, e As KeyEventArgs)
        If e.KeyCode = Keys.Up OrElse e.KeyCode = Keys.Down Then
            ChangeBatches(If(e.KeyCode = Keys.Up, 1, -1))
            e.Handled = True
        ElseIf e.KeyCode = Keys.Enter Then
            e.SuppressKeyPress = True
            _save.PerformClick()
        End If
    End Sub

    ' ---------- The check ----------

    Protected Overrides Async Function LoadAsync() As Task
        Dim recipes = Await _boms.GetRecipesAsync()
        If IsDisposed Then Return
        FillProducts(recipes.Where(Function(r) r.Materials.Count > 0).ToList())
        If Chosen Is Nothing Then
            _grid.Loading = False
            _grid.SetEmptyMessage("No product has a recipe yet.")
            _save.Enabled = False
            Return
        End If

        Dim product = Chosen
        Dim pieces = ReadPieces()
        If Not pieces.HasValue OrElse pieces.Value <= 0 OrElse pieces.Value <> Math.Floor(pieces.Value) Then
            _batches.Text = ""
            _grid.Loading = False
            _grid.SetEmptyMessage("Type how many pieces to see the material check.")
            _grid.ForgetRows()
            _grid.SetRows(New List(Of MaterialCheck), Function(m) m.MaterialId, Function(m) "")
            _note.SetNote(NoteKind.Info, "")
            Return
        End If

        Dim check = Await _productions.CheckMaterialsAsync(product.ProductId, pieces.Value)
        If IsDisposed Then Return
        ' Typed on in the meantime: a newer check follows
        If Chosen Is Nothing OrElse Chosen.ProductId <> product.ProductId OrElse Not Nullable.Equals(ReadPieces(), pieces) Then Return
        _grid.Loading = False
        _grid.ForgetRows()
        _grid.SetRows(check, Function(m) m.MaterialId, Function(m) "")
        _batches.Text = $"{Display.Batches(check(0).Batches)} of {Display.Quantity(product.BatchSize, 0)} pieces"
        ShowResult(check, pieces.Value)
    End Function

    Private Sub ShowResult(check As List(Of MaterialCheck), pieces As Decimal)
        Dim shortOnes = check.Where(Function(m) m.ShortQty > 0).Select(Function(m) m.MaterialName).ToList()
        If shortOnes.Count = 0 Then
            _note.SetNote(NoteKind.Good, $"There is enough of everything for **{Display.Quantity(pieces, 0)} pieces** .")
            Return
        End If
        Dim names = If(shortOnes.Count = 1, shortOnes(0) & " is", String.Join(", ", shortOnes.Take(shortOnes.Count - 1)) & " and " & shortOnes.Last() & " are")
        Dim most = check.Min(Function(m) m.EnoughFor)
        _note.SetNote(NoteKind.Warning, $"**{names} short.** You can save this as planned, but it cannot start until stock arrives. " &
            If(most > 0, $"The most you can make now is **{Display.Quantity(most, 0)} pieces** .", "You cannot make any now."))
    End Sub

    Protected Overrides Sub ShowLoadFailed(message As String)
        _grid.Loading = False
        _grid.SetEmptyMessage(message, "Try again")
    End Sub

    ' Fills the list only if the products changed, and keeps the chosen one
    Private Sub FillProducts(recipes As List(Of ProductRecipe))
        Dim isSame = recipes.Select(Function(r) $"{r.ProductId}|{r.ProductName}|{r.BatchSize}").SequenceEqual(_recipes.Select(Function(r) $"{r.ProductId}|{r.ProductName}|{r.BatchSize}"))
        _recipes = recipes
        If isSame Then Return
        Dim isFirst = _products.Items.Count = 0
        _isFilling = True
        _products.Items.Clear()
        _products.Items.AddRange(recipes.Cast(Of Object)().ToArray())
        _products.SelectedItem = If(recipes.FirstOrDefault(Function(r) r.ProductId = _wantedId), recipes.FirstOrDefault())
        _isFilling = False
        If isFirst AndAlso _pieces.Text = "" Then OnProductChosen()
        _save.Enabled = recipes.Count > 0
    End Sub

    ' ---------- Saving ----------

    Private Async Sub OnSave(sender As Object, e As EventArgs)
        If Chosen Is Nothing OrElse _save.Working Then Return
        Dim pieces = ReadPieces()
        If Not pieces.HasValue Then
            Toast.Show(Me, ToastKind.Error, "Type how many pieces to make.")
            _pieces.FocusText()
            Return
        End If
        _save.Working = True
        Dim order As ProductionOrder
        Try
            order = Await _productions.CreateAsync(Chosen.ProductId, pieces.Value, _date.Value, _remarks.Text)
        Catch ex As Exception
            If IsDisposed Then Return
            AppErrors.Show(Me, ex, "Create a production")
            _pieces.FocusText()
            Return
        Finally
            If Not IsDisposed Then _save.Working = False
        End Try
        If IsDisposed Then Return
        Toast.Show(Me, ToastKind.Success, If(order.ProductionNo = "", "Production planned", $"Production {order.ProductionNo} planned"))
        _remarks.Text = ""
        _pieces.Text = Display.Plain(Chosen.BatchSize)
        RequestOpen(New PageRequest With {.Page = PageName.Productions, .ProductionId = order.ProductionId})
    End Sub

    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing Then _typing.Dispose()
        MyBase.Dispose(disposing)
    End Sub
End Class
