Imports System.Collections.Generic
Imports System.Drawing
Imports System.Linq
Imports System.Threading.Tasks
Imports System.Windows.Forms

''' <summary>Pick a product, see its recipe, the stock of each material, and how many pieces can be made (R1). Viewing only.</summary>
Public Class BomPage
    Inherits AppPage

    Private ReadOnly _boms As BomService
    Private ReadOnly _search As New AppTextBox With {.Dock = DockStyle.Fill, .Icon = Icons.Search, .Hint = "Search product", .AccessibleName = "Search product", .MaxLength = 60}
    Private ReadOnly _products As New ProductListBox With {.Dock = DockStyle.Fill, .AccessibleName = "Finished products"}
    Private ReadOnly _noMatch As New Label With {.Dock = DockStyle.Fill, .TextAlign = ContentAlignment.MiddleCenter, .ForeColor = Theme.Muted, .Visible = False}
    Private ReadOnly _photo As New PhotoBox With {.Dock = DockStyle.Left, .Width = 64}
    Private ReadOnly _name As New Label With {.Dock = DockStyle.Top, .Height = 32, .Font = Theme.PageTitleFont, .UseMnemonic = False, .TextAlign = ContentAlignment.BottomLeft}
    Private ReadOnly _recipe As New Label With {.Dock = DockStyle.Top, .Height = 26, .ForeColor = Theme.Muted, .UseMnemonic = False}
    Private ReadOnly _newButton As New AppButton With {.Text = "New production", .Icon = Icons.Add, .Kind = ButtonKind.Primary, .AutoSize = True, .Dock = DockStyle.Right, .Visible = False}
    Private ReadOnly _grid As New AppGrid With {.Dock = DockStyle.Fill, .AccessibleName = "Recipe"}
    Private ReadOnly _note As New NoteBox With {.Dock = DockStyle.Fill}
    Private ReadOnly _explain As New Label With {.Dock = DockStyle.Fill, .Font = Theme.SmallFont, .ForeColor = Theme.Muted,
        .Text = "Available is the stock on hand without expired lots, minus materials set aside for productions in progress."}
    Private ReadOnly _canEdit As Boolean

    Private _all As New List(Of ProductRecipe)
    Private _wantedId As Integer
    Private _isFilling As Boolean

    Public Sub New(boms As BomService, canEdit As Boolean)
        _boms = boms
        _canEdit = canEdit
        Title = "Bill of materials"
        SuspendLayout()
        Padding = New Padding(24, 20, 24, 20)

        Dim columns As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 2, .RowCount = 1}
        columns.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 296))
        columns.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        columns.RowStyles.Add(New RowStyle(SizeType.Percent, 100))

        Dim left As New AppPanel With {.Dock = DockStyle.Fill, .Margin = New Padding(0, 0, 16, 0), .Padding = New Padding(12)}
        Dim searchRow As New Panel With {.Dock = DockStyle.Top, .Height = 46, .Padding = New Padding(0, 0, 0, 10)}
        searchRow.Controls.Add(_search)
        left.Controls.Add(_products)
        left.Controls.Add(_noMatch)
        left.Controls.Add(searchRow)

        Dim right As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 1, .RowCount = 4, .Margin = New Padding(0)}
        right.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        right.RowStyles.Add(New RowStyle(SizeType.Absolute, 112))
        right.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
        right.RowStyles.Add(New RowStyle(SizeType.AutoSize))
        right.RowStyles.Add(New RowStyle(SizeType.Absolute, 26))

        Dim head As New AppPanel With {.Dock = DockStyle.Fill, .Margin = New Padding(0, 0, 0, 16)}
        Dim words As New Panel With {.Dock = DockStyle.Fill, .Padding = New Padding(16, 2, 0, 0)}
        words.Controls.Add(_recipe)
        words.Controls.Add(_name)
        Dim buttonHolder As New Panel With {.Dock = DockStyle.Right, .Width = 160, .Padding = New Padding(0, 14, 0, 14)}
        buttonHolder.Controls.Add(_newButton)
        head.Controls.Add(words)
        head.Controls.Add(buttonHolder)
        head.Controls.Add(_photo)

        _grid.AddTextColumn(NameOf(RecipeMaterial.MaterialCode), "Code", 11)
        _grid.AddTextColumn(NameOf(RecipeMaterial.MaterialName), "Raw material", 22)
        _grid.AddTextNumberColumn(NameOf(RecipeMaterial.PerBatchText), "Per batch", 12)
        _grid.AddTextColumn(NameOf(RecipeMaterial.UnitCode), "Unit", 7)
        _grid.AddTextNumberColumn(NameOf(RecipeMaterial.OnHandText), "On hand", 12)
        _grid.AddTextNumberColumn(NameOf(RecipeMaterial.AvailableText), "Available", 12)
        _grid.AddTextNumberColumn(NameOf(RecipeMaterial.EnoughForText), "Enough for", 14)
        _grid.AddDrawnColumn(NameOf(RecipeMaterial.Watch), "Watch", 18)
        _grid.HideWhenNarrow(NameOf(RecipeMaterial.MaterialCode), 750)
        _grid.HideSelection()
        _grid.Margin = New Padding(0, 0, 0, 16)
        _note.Margin = New Padding(0, 0, 0, 8)
        _explain.Margin = New Padding(0)

        right.Controls.Add(head, 0, 0)
        right.Controls.Add(_grid, 0, 1)
        right.Controls.Add(_note, 0, 2)
        right.Controls.Add(_explain, 0, 3)
        columns.Controls.Add(left, 0, 0)
        columns.Controls.Add(right, 1, 0)
        Controls.Add(columns)
        ResumeLayout(True)

        _grid.Loading = True
        _note.SetNote(NoteKind.Info, "")
        AddHandler _search.TextChanged, Sub() FillList()
        AddHandler _products.SelectedIndexChanged, Sub() If Not _isFilling Then ShowRecipe()
        AddHandler _newButton.Click, AddressOf OnNewProduction
        AddHandler _grid.EmptyActionClick, Async Sub() Await RefreshAsync()
    End Sub

    Public Overrides Sub Open(request As PageRequest)
        If request.ProductId <> 0 Then
            _wantedId = request.ProductId
            _search.Text = ""
            FillList()
        End If
        _products.Focus()
    End Sub

    Public Overrides Function FocusSearch() As Boolean
        _search.FocusText()
        Return True
    End Function

    Protected Overrides Async Function LoadAsync() As Task
        _all = Await _boms.GetRecipesAsync()
        If IsDisposed Then Return
        _grid.Loading = False
        FillList()
    End Function

    Protected Overrides Sub ShowLoadFailed(message As String)
        _grid.Loading = False
        _grid.SetEmptyMessage(message, "Try again")
    End Sub

    ' Fills the list again and keeps the chosen product
    Private Sub FillList()
        Dim words = _search.Text.Trim()
        Dim matches = _all.Where(Function(p) p.ProductName.IndexOf(words, StringComparison.CurrentCultureIgnoreCase) >= 0 OrElse
                                             p.ProductCode.IndexOf(words, StringComparison.OrdinalIgnoreCase) >= 0).ToList()
        Dim chosen = matches.FirstOrDefault(Function(p) p.ProductId = _wantedId)
        If chosen Is Nothing Then chosen = matches.FirstOrDefault()

        _isFilling = True
        Dim top = _products.TopIndex
        _products.BeginUpdate()
        _products.Items.Clear()
        _products.Items.AddRange(matches.Cast(Of Object)().ToArray())
        _products.SelectedItem = chosen
        If top < matches.Count AndAlso top >= 0 Then _products.TopIndex = top
        _products.EndUpdate()
        _isFilling = False

        _products.Visible = matches.Count > 0
        _noMatch.Visible = matches.Count = 0
        _noMatch.Text = If(_all.Count = 0, "No finished products yet.", "Nothing matches your search.")
        ShowRecipe()
    End Sub

    Private Sub ShowRecipe()
        Dim product = TryCast(_products.SelectedItem, ProductRecipe)
        If product Is Nothing Then
            _name.Text = ""
            _recipe.Text = ""
            _photo.SetPhoto("", "")
            _newButton.Visible = False
            _grid.SetRows(New List(Of RecipeMaterial), Function(m) m.MaterialId, Function(m) "")
            _grid.ForgetRows()   ' the first recipe is not a change, so it does not light up
            _grid.SetEmptyMessage(If(HasData OrElse _all.Count > 0, "Choose a product to see its recipe.", ""))
            _note.SetNote(NoteKind.Info, "")
            Return
        End If
        If product.ProductId <> _wantedId Then _grid.ForgetRows()
        _wantedId = product.ProductId

        _name.Text = product.ProductName
        _photo.SetPhoto(product.ImageFile, product.ProductName)
        Dim hasRecipe = product.Materials.Count > 0
        _recipe.Text = If(hasRecipe, $"Version {product.VersionNo}, in use. One batch makes {Display.Quantity(product.BatchSize, 0)} pieces.", product.ProductCode)
        _newButton.Visible = _canEdit AndAlso hasRecipe
        _grid.SetEmptyMessage("This product has no recipe yet.")
        _grid.SetRows(product.Materials, Function(m) m.MaterialId, Function(m) $"{m.OnHand}|{m.Available}|{m.Watch.Name}|{m.QtyPerBatch}")

        If Not hasRecipe Then
            _note.SetNote(NoteKind.Info, "")
        ElseIf product.CanMake <= 0 Then
            _note.SetNote(NoteKind.Bad, $"**You cannot make this now.** There is not enough {product.RunsOutFirst.MaterialName}.")
        Else
            _note.SetNote(NoteKind.Info, $"You can make **{Display.Quantity(product.CanMake, 0)} pieces** with the available stock. The first to run out is **{product.RunsOutFirst.MaterialName}** .")
        End If
    End Sub

    Private Sub OnNewProduction(sender As Object, e As EventArgs)
        RequestOpen(New PageRequest With {.Page = PageName.NewProduction, .ProductId = _wantedId})
    End Sub
End Class
