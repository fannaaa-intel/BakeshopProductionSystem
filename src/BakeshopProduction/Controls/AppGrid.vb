Imports System.Collections.Generic
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Linq
Imports System.Windows.Forms

''' <summary>How much of a total is done, for a progress column.</summary>
Public Structure ProgressValue
    Implements IFormattable

    Public ReadOnly Property Done As Decimal
    Public ReadOnly Property Total As Decimal

    Public Sub New(done As Decimal, total As Decimal)
        Me.Done = done
        Me.Total = total
    End Sub

    Public ReadOnly Property Share As Double
        Get
            Return If(Total <= 0, 0.0, CDbl(Done / Total))
        End Get
    End Property

    Public Overloads Function ToString(format As String, formatProvider As IFormatProvider) As String Implements IFormattable.ToString
        Return Done.ToString("#,0", Globalization.CultureInfo.InvariantCulture)
    End Function

    Public Overrides Function ToString() As String
        Return ToString(Nothing, Nothing)
    End Function
End Structure

''' <summary>A product for a photo column.</summary>
Public Structure ProductValue
    Public ReadOnly Property Name As String
    Public ReadOnly Property ImageFile As String

    Public Sub New(name As String, imageFile As String)
        Me.Name = name
        Me.ImageFile = imageFile
    End Sub

    Public Overrides Function ToString() As String
        Return Name
    End Function
End Structure

''' <summary>A quantity with its sign and unit: green for more, red for less.</summary>
Public Structure SignedValue
    Public ReadOnly Property Value As Decimal
    Public ReadOnly Property Text As String

    Public Sub New(value As Decimal, decimals As Integer, unit As String)
        Me.Value = value
        Text = (If(value > 0, "+", "") & Display.Quantity(value, decimals) & " " & unit).TrimEnd()
    End Sub

    Public Overrides Function ToString() As String
        Return Text
    End Function
End Structure

''' <summary>A status for a pill column: the code gives the colour, the name is shown.</summary>
Public Structure StatusValue
    Public ReadOnly Property Code As String
    Public ReadOnly Property Name As String

    Public Sub New(code As String, name As String)
        Me.Code = code
        Me.Name = name
    End Sub

    Public Overrides Function ToString() As String
        Return Name
    End Function
End Structure

''' <summary>The one table of the app: a header band, a thin line under each row, whole row selected, read-only.
''' Draws status pills and progress bars, sorts when a header is clicked, and has empty, loading and "just changed" states.</summary>
Public Class AppGrid
    Inherits DataGridView

    Private Const HighlightMs As Integer = 2000

    Private ReadOnly _loadingDelay As New Timer With {.Interval = 300}
    Private ReadOnly _highlightTimer As New Timer With {.Interval = 40}
    Private ReadOnly _emptyButton As New AppButton With {.Visible = False, .AutoSize = True}
    Private _emptyText As String = ""
    Private _hidesSelection As Boolean
    Private _loading As Boolean
    Private _showPlaceholders As Boolean
    Private _highlighted As New List(Of DataGridViewRow)
    Private _highlightStart As Date
    Private _hoverRow As Integer = -1
    ' Where the mouse holds the scroll thumb, or -1
    Private _thumbGrip As Integer = -1
    Private _isThumbHot As Boolean
    Private _wheel As Integer
    Private ReadOnly _onlyWhenWide As New Dictionary(Of DataGridViewColumn, Integer)
    Private ReadOnly _weights As New Dictionary(Of DataGridViewColumn, Single)
    Private _known As Dictionary(Of Integer, String)
    Private _window As Form
    Private ReadOnly _hint As New ToolTip()
    ' The column that gives the order, or nothing for the order of the page
    Private _sortColumn As String = ""
    Private _isSortedDown As Boolean
    Private _hoverHeader As Integer = -1
    Private _sortAgain As Action
    Private ReadOnly _sortValues As New Dictionary(Of String, String)

    ''' <summary>The button under the empty message was clicked.</summary>
    Public Event EmptyActionClick As EventHandler

    Public Sub New()
        DoubleBuffered = True
        AutoGenerateColumns = False
        [ReadOnly] = True
        AllowUserToAddRows = False
        AllowUserToDeleteRows = False
        AllowUserToResizeRows = False
        AllowUserToResizeColumns = False
        AllowUserToOrderColumns = False
        MultiSelect = False
        ShowCellToolTips = False
        SelectionMode = DataGridViewSelectionMode.FullRowSelect
        RowHeadersVisible = False
        BorderStyle = BorderStyle.None
        CellBorderStyle = DataGridViewCellBorderStyle.None
        ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None
        EnableHeadersVisualStyles = False
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        StandardTab = True
        ScrollBars = ScrollBars.None
        BackgroundColor = Theme.Surface

        Dim sidePadding = Theme.Px(12)
        ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing
        ColumnHeadersHeight = Theme.Px(Theme.HeaderHeight)
        RowTemplate.Height = Theme.Px(Theme.RowHeight)
        ColumnHeadersDefaultCellStyle = New DataGridViewCellStyle With {
            .BackColor = Theme.TableHead, .ForeColor = Theme.Muted, .Font = Theme.SmallStrongFont,
            .SelectionBackColor = Theme.TableHead, .SelectionForeColor = Theme.Muted,
            .Alignment = DataGridViewContentAlignment.MiddleLeft, .Padding = New Padding(sidePadding, 0, sidePadding, 0),
            .WrapMode = DataGridViewTriState.False}
        DefaultCellStyle = New DataGridViewCellStyle With {
            .BackColor = Theme.Surface, .ForeColor = Theme.Text, .Font = Theme.BodyFont,
            .SelectionBackColor = Theme.Selected, .SelectionForeColor = Theme.Text,
            .Alignment = DataGridViewContentAlignment.MiddleLeft, .Padding = New Padding(sidePadding, 0, sidePadding, 0),
            .WrapMode = DataGridViewTriState.False}

        Controls.Add(_emptyButton)
        AddHandler _emptyButton.Click, Sub(s, e) RaiseEvent EmptyActionClick(Me, EventArgs.Empty)
        AddHandler _loadingDelay.Tick, AddressOf ShowPlaceholders
        AddHandler _highlightTimer.Tick, AddressOf FadeHighlight
    End Sub

    ''' <summary>For a table that is only read: no row looks chosen.</summary>
    Public Sub HideSelection()
        _hidesSelection = True
        DefaultCellStyle.SelectionBackColor = Theme.Surface
        TabStop = False
    End Sub

    ' ---------- Columns ----------

    ''' <summary>Adds a text column. The weight shares the width with the other columns.</summary>
    Public Function AddTextColumn(propertyName As String, header As String, weight As Single, Optional format As String = "") As DataGridViewColumn
        Return AddColumn(propertyName, header, weight, format, False)
    End Function

    ''' <summary>Adds a number column, aligned right.</summary>
    Public Function AddNumberColumn(propertyName As String, header As String, weight As Single, Optional format As String = "#,0") As DataGridViewColumn
        Return AddColumn(propertyName, header, weight, format, True)
    End Function

    ''' <summary>Adds a column of numbers that are already written out with their unit's decimals, aligned right.</summary>
    Public Function AddTextNumberColumn(propertyName As String, header As String, weight As Single) As DataGridViewColumn
        Return AddColumn(propertyName, header, weight, "", True)
    End Function

    ''' <summary>Adds a column for a StatusValue (pill), a ProgressValue (bar and number), a ProductValue (photo and name) or a SignedValue.</summary>
    Public Function AddDrawnColumn(propertyName As String, header As String, weight As Single, Optional alignRight As Boolean = False) As DataGridViewColumn
        Return AddColumn(propertyName, header, weight, "", alignRight)
    End Function

    ''' <summary>Leaves a column out when the table is narrower than this, so the others stay readable.</summary>
    Public Sub HideWhenNarrow(propertyName As String, widthNeeded As Integer)
        _onlyWhenWide.Add(Columns(propertyName), widthNeeded)
    End Sub

    Private Sub ShowColumnsThatFit()
        If _onlyWhenWide Is Nothing Then Return
        For Each pair In _onlyWhenWide
            Dim fits = Width >= Theme.Px(pair.Value)
            If pair.Key.Visible <> fits Then pair.Key.Visible = fits
        Next
    End Sub

    Private Function AddColumn(propertyName As String, header As String, weight As Single, format As String, alignRight As Boolean) As DataGridViewColumn
        Dim column As New DataGridViewTextBoxColumn With {
            .Name = propertyName, .DataPropertyName = propertyName, .HeaderText = header, .FillWeight = weight,
            .SortMode = DataGridViewColumnSortMode.NotSortable}
        column.DefaultCellStyle.Format = format
        column.DefaultCellStyle.FormatProvider = Globalization.CultureInfo.InvariantCulture
        If alignRight Then
            column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
            column.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight
        End If
        Columns.Add(column)
        _weights.Add(column, weight)
        Return column
    End Function

    ' Setting a minimum width also changes the weights of the columns. They must stay what the page asked for.
    Protected Overrides Sub OnColumnMinimumWidthChanged(e As DataGridViewColumnEventArgs)
        MyBase.OnColumnMinimumWidthChanged(e)
        For Each column As DataGridViewColumn In Columns
            Dim weight As Single
            If _weights.TryGetValue(column, weight) AndAlso column.FillWeight <> weight Then column.FillWeight = weight
        Next
    End Sub

    ' ---------- The order of the rows ----------

    ''' <summary>False for a table that shows only a part of all rows: sorting that part would look like the whole.</summary>
    Public Property CanSort As Boolean = True

    ''' <summary>Sorts a column by another value than the words it shows, for example the days left.</summary>
    Public Sub SortBy(propertyName As String, valueProperty As String)
        _sortValues(propertyName) = valueProperty
    End Sub

    ' First click up, second click down, third click back to the order of the page
    Protected Overrides Sub OnColumnHeaderMouseClick(e As DataGridViewCellMouseEventArgs)
        MyBase.OnColumnHeaderMouseClick(e)
        If Not CanSort OrElse e.Button <> MouseButtons.Left OrElse Rows.Count = 0 Then Return
        Dim name = Columns(e.ColumnIndex).DataPropertyName
        If name <> _sortColumn Then
            _sortColumn = name
            _isSortedDown = False
        ElseIf Not _isSortedDown Then
            _isSortedDown = True
        Else
            _sortColumn = ""
            _isSortedDown = False
        End If
        _sortAgain?.Invoke()
        ScrollToRow(0)
        Invalidate()
    End Sub

    ' A report brings its own columns. The order belongs to the old ones.
    Protected Overrides Sub OnColumnRemoved(e As DataGridViewColumnEventArgs)
        MyBase.OnColumnRemoved(e)
        _weights.Remove(e.Column)
        If e.Column.DataPropertyName = _sortColumn Then _sortColumn = ""
        _hoverHeader = -1
    End Sub

    Private Function InOrder(Of T)(items As List(Of T)) As List(Of T)
        If _sortColumn = "" OrElse Not CanSort Then Return items
        Dim from = _sortColumn
        If _sortValues.ContainsKey(from) Then from = _sortValues(from)
        Dim reader = GetType(T).GetProperty(from)
        If reader Is Nothing Then Return items
        Dim keyed = items.Select(Function(item) New KeyValuePair(Of T, SortKey)(item, SortKey.Of(reader.GetValue(item)))).ToList()
        ' What is empty stays at the end in both directions
        Dim filled = keyed.Where(Function(k) Not k.Value.IsEmpty)
        Dim sorted = If(_isSortedDown, filled.OrderByDescending(Function(k) k.Value), filled.OrderBy(Function(k) k.Value))
        Return sorted.Concat(keyed.Where(Function(k) k.Value.IsEmpty)).Select(Function(k) k.Key).ToList()
    End Function

    ' ---------- Empty, loading, just changed ----------

    ''' <summary>What to say when there are no rows, with an optional button.</summary>
    Public Sub SetEmptyMessage(message As String, Optional actionText As String = "")
        _emptyText = message
        _emptyButton.Text = actionText
        UpdateEmptyButton()
        Invalidate()
    End Sub

    ''' <summary>True while rows are being read. Grey rows appear only if it takes more than 0.3 seconds.</summary>
    Public Property Loading As Boolean
        Get
            Return _loading
        End Get
        Set(value As Boolean)
            _loading = value
            _loadingDelay.Enabled = value
            If Not value Then _showPlaceholders = False
            UpdateEmptyButton()
            Invalidate()
        End Set
    End Property

    ''' <summary>True while SetRows works: the selection events in between mean nothing.</summary>
    Public ReadOnly Property IsFilling As Boolean

    ''' <summary>Shows new rows and keeps the selected row and the scroll place. Rows that are new or look different light up.
    ''' look gives everything that matters in one text. Nothing happens if all rows are the same.</summary>
    Public Sub SetRows(Of T)(items As List(Of T), keyOf As Func(Of T, Integer), look As Func(Of T, String), Optional selectKey As Integer = 0)
        Dim unsorted = items
        _sortAgain = Sub() SetRows(unsorted, keyOf, look)
        items = InOrder(items)
        Dim looks = items.ToDictionary(keyOf, look)
        Dim isSame = _known IsNot Nothing AndAlso DataSource IsNot Nothing AndAlso _known.Count = looks.Count AndAlso
            DirectCast(DataSource, IEnumerable(Of T)).Select(keyOf).SequenceEqual(looks.Keys) AndAlso
            looks.All(Function(pair) _known(pair.Key) = pair.Value)
        Dim isWanted = selectKey <> 0
        If Not isWanted AndAlso CurrentRow IsNot Nothing Then selectKey = keyOf(DirectCast(CurrentRow.DataBoundItem, T))
        ' The first row in view stays the first one, also if new rows come in above it. At the very top, new rows are seen at once.
        Dim top = FirstDisplayedScrollingRowIndex
        Dim topKey = If(top > 0 AndAlso top < Rows.Count, keyOf(DirectCast(Rows(top).DataBoundItem, T)), 0)

        _IsFilling = True
        Try
            If Not isSame Then
                ClearHighlight()
                DataSource = items
            End If
            Dim index = items.FindIndex(Function(item) keyOf(item) = selectKey)
            If index >= 0 AndAlso ColumnCount > 0 AndAlso (CurrentRow Is Nothing OrElse CurrentRow.Index <> index) Then CurrentCell = Rows(index).Cells(0)
            If Not isSame AndAlso Not isWanted AndAlso topKey <> 0 Then
                Dim place = items.FindIndex(Function(item) keyOf(item) = topKey)
                ScrollToRow(If(place >= 0, place, top))
            End If
            If Not isSame AndAlso _known IsNot Nothing Then
                Dim before = _known
                HighlightRows(Enumerable.Range(0, items.Count).Where(
                    Function(i)
                        Dim old As String = Nothing
                        Dim key = keyOf(items(i))
                        Return Not before.TryGetValue(key, old) OrElse old <> looks(key)
                    End Function))
            End If
        Finally
            _IsFilling = False
        End Try
        _known = looks
    End Sub

    ''' <summary>The next rows are another list, for example after a new filter: nothing lights up.</summary>
    Public Sub ForgetRows()
        _known = Nothing
    End Sub

    ''' <summary>Lights up one row for 2 seconds after a change.</summary>
    Public Sub HighlightRow(rowIndex As Integer)
        If rowIndex >= 0 AndAlso rowIndex < Rows.Count Then HighlightRows({rowIndex})
    End Sub

    Private Sub HighlightRows(indexes As IEnumerable(Of Integer))
        ClearHighlight()
        _highlighted = indexes.Select(Function(i) Rows(i)).ToList()
        If _highlighted.Count = 0 Then Return
        _highlightStart = Date.UtcNow
        FadeHighlight(Me, EventArgs.Empty)
        _highlightTimer.Start()
    End Sub

    Private Sub FadeHighlight(sender As Object, e As EventArgs)
        Dim passed = (Date.UtcNow - _highlightStart).TotalMilliseconds / HighlightMs
        If passed >= 1 Then
            ClearHighlight()
            Return
        End If
        ' Stays bright for the first half, then fades
        Dim strength = 0.6 * Math.Min(1.0, (1 - passed) * 2)
        For Each row In _highlighted.Where(Function(r) r.DataGridView Is Me)
            row.DefaultCellStyle.BackColor = Theme.Blend(Theme.Surface, Theme.Mark, strength)
            row.DefaultCellStyle.SelectionBackColor = Theme.Blend(Theme.Selected, Theme.Mark, strength)
        Next
    End Sub

    Private Sub ClearHighlight()
        _highlightTimer.Stop()
        For Each row In _highlighted.Where(Function(r) r.DataGridView Is Me)
            row.DefaultCellStyle.BackColor = Color.Empty
            row.DefaultCellStyle.SelectionBackColor = Color.Empty
        Next
        _highlighted.Clear()
    End Sub

    ' The row under the mouse gets a soft tint
    Protected Overrides Sub OnCellMouseEnter(e As DataGridViewCellEventArgs)
        MyBase.OnCellMouseEnter(e)
        SetHover(e.RowIndex)
        SetHoverHeader(If(e.RowIndex < 0 AndAlso CanSort AndAlso Rows.Count > 0, e.ColumnIndex, -1))
        ShowHint(e)
    End Sub

    ' A header that can be clicked says so
    Private Sub SetHoverHeader(column As Integer)
        If column = _hoverHeader Then Return
        _hoverHeader = column
        Cursor = If(column >= 0, Cursors.Hand, Cursors.Default)
        Invalidate(New Rectangle(0, 0, Width, ColumnHeadersHeight))
    End Sub

    Protected Overrides Sub OnMouseLeave(e As EventArgs)
        MyBase.OnMouseLeave(e)
        SetHover(-1)
        SetHoverHeader(-1)
        SetThumbHot(False)
        _hint.Hide(Me)
    End Sub

    Private Sub SetHover(row As Integer)
        If row = _hoverRow Then Return
        Dim old = _hoverRow
        _hoverRow = row
        If old >= 0 AndAlso old < Rows.Count Then InvalidateRow(old)
        If row >= 0 AndAlso row < Rows.Count Then InvalidateRow(row)
    End Sub

    Protected Overrides Sub OnCellFormatting(e As DataGridViewCellFormattingEventArgs)
        MyBase.OnCellFormatting(e)
        If e.RowIndex = _hoverRow AndAlso e.RowIndex >= 0 AndAlso Rows(e.RowIndex).DefaultCellStyle.BackColor.IsEmpty Then e.CellStyle.BackColor = Theme.Back
    End Sub

    Private Sub ShowPlaceholders(sender As Object, e As EventArgs)
        _loadingDelay.Stop()
        _showPlaceholders = _loading
        Invalidate()
    End Sub

    Private Sub UpdateEmptyButton()
        _emptyButton.Visible = Rows.Count = 0 AndAlso Not _loading AndAlso _emptyButton.Text <> ""
        If Not _emptyButton.Visible Then Return
        _emptyButton.Size = _emptyButton.GetPreferredSize(Size.Empty)
        _emptyButton.Location = New Point((Width - _emptyButton.Width) \ 2, EmptyTop() + Theme.Px(36))
    End Sub

    Private Function EmptyTop() As Integer
        Return ColumnHeadersHeight + Math.Max(Theme.Px(24), (Height - ColumnHeadersHeight) \ 2 - Theme.Px(48))
    End Function

    Protected Overrides Sub OnRowsAdded(e As DataGridViewRowsAddedEventArgs)
        MyBase.OnRowsAdded(e)
        UpdateEmptyButton()
    End Sub

    Protected Overrides Sub OnRowsRemoved(e As DataGridViewRowsRemovedEventArgs)
        MyBase.OnRowsRemoved(e)
        UpdateEmptyButton()
    End Sub

    ' ---------- The whole text while the mouse is on a cell that cuts it off ----------

    ' Own hint, because the built-in one stays above the sign-in page when the app locks
    Private Sub ShowHint(e As DataGridViewCellEventArgs)
        _hint.Hide(Me)
        If e.RowIndex < 0 OrElse e.ColumnIndex < 0 Then Return
        Dim value = Me(e.ColumnIndex, e.RowIndex).Value
        Dim hasPhoto = TypeOf value Is ProductValue
        Dim words = If(hasPhoto, value.ToString(), TryCast(value, String))
        If String.IsNullOrEmpty(words) Then Return
        Dim place = GetCellDisplayRectangle(e.ColumnIndex, e.RowIndex, False)
        If Draw.Measure(words, Theme.BodyFont).Width <= place.Width - Theme.Px(If(hasPhoto, 58, 22)) Then Return
        _hint.Show(words, Me, place.Left + Theme.Px(8), place.Bottom, 5000)
    End Sub

    ' A window does not tell its controls that it was hidden, so the table listens to the window.
    Protected Overrides Sub OnHandleCreated(e As EventArgs)
        MyBase.OnHandleCreated(e)
        Dim window = FindForm()
        If window Is _window Then Return
        StopListening()
        _window = window
        If _window IsNot Nothing Then AddHandler _window.VisibleChanged, AddressOf OnWindowVisible
    End Sub

    Private Sub OnWindowVisible(sender As Object, e As EventArgs)
        If Not _window.Visible Then _hint.Hide(Me)
    End Sub

    Private Sub StopListening()
        If _window IsNot Nothing Then RemoveHandler _window.VisibleChanged, AddressOf OnWindowVisible
        _window = Nothing
    End Sub

    Protected Overrides Sub OnSizeChanged(e As EventArgs)
        MyBase.OnSizeChanged(e)
        ShowColumnsThatFit()
        If _emptyButton IsNot Nothing Then UpdateEmptyButton()
        Invalidate()
    End Sub

    ' An empty table would draw a dotted line around itself
    Protected Overrides ReadOnly Property ShowFocusCues As Boolean
        Get
            Return Rows.Count > 0 AndAlso MyBase.ShowFocusCues
        End Get
    End Property

    ' ---------- Slim scroll thumb instead of the Windows scroll bar ----------

    Private ReadOnly Property LastFirstRow As Integer
        Get
            Return Math.Max(0, Rows.Count - Math.Max(1, DisplayedRowCount(False)))
        End Get
    End Property

    Private ReadOnly Property RowsArea As Rectangle
        Get
            Return New Rectangle(0, ColumnHeadersHeight, Width, Height - ColumnHeadersHeight)
        End Get
    End Property

    ' Empty if everything fits
    Private Function ThumbBounds() As Rectangle
        If Rows.Count = 0 OrElse FirstDisplayedScrollingRowIndex < 0 Then Return Rectangle.Empty
        Return Draw.ScrollThumbBounds(RowsArea, FirstDisplayedScrollingRowIndex, Rows.Count - LastFirstRow, Rows.Count)
    End Function

    Private Sub SetThumbHot(value As Boolean)
        If value = _isThumbHot Then Return
        _isThumbHot = value
        Invalidate()
    End Sub

    Private Sub ScrollToRow(row As Integer)
        If Rows.Count = 0 OrElse Height <= ColumnHeadersHeight Then Return
        Dim wanted = Math.Max(0, Math.Min(LastFirstRow, row))
        If wanted <> FirstDisplayedScrollingRowIndex Then FirstDisplayedScrollingRowIndex = wanted
    End Sub

    Protected Overrides Sub OnMouseWheel(e As MouseEventArgs)
        ' A touch pad sends many small steps
        _wheel += e.Delta
        Dim steps = _wheel \ 40
        _wheel -= steps * 40
        If steps <> 0 Then ScrollToRow(FirstDisplayedScrollingRowIndex - steps)
        DirectCast(e, HandledMouseEventArgs).Handled = True
    End Sub

    Protected Overrides Sub OnScroll(e As ScrollEventArgs)
        MyBase.OnScroll(e)
        ' Windows moves the picture of the rows, and the thumb with it
        Invalidate()
    End Sub

    Protected Overrides Sub OnMouseDown(e As MouseEventArgs)
        Dim thumb = ThumbBounds()
        If Not thumb.IsEmpty AndAlso e.X >= thumb.X - Theme.Px(4) AndAlso e.Y > ColumnHeadersHeight Then
            _thumbGrip = If(e.Y >= thumb.Top AndAlso e.Y <= thumb.Bottom, e.Y - thumb.Top, thumb.Height \ 2)
            DragThumb(e.Y)
            Return
        End If
        MyBase.OnMouseDown(e)
    End Sub

    Protected Overrides Sub OnMouseMove(e As MouseEventArgs)
        If _thumbGrip >= 0 Then
            DragThumb(e.Y)
            Return
        End If
        Dim thumb = ThumbBounds()
        SetThumbHot(Not thumb.IsEmpty AndAlso e.X >= thumb.X - Theme.Px(4) AndAlso e.Y > ColumnHeadersHeight)
        MyBase.OnMouseMove(e)
    End Sub

    Protected Overrides Sub OnMouseUp(e As MouseEventArgs)
        If _thumbGrip < 0 Then
            MyBase.OnMouseUp(e)
        Else
            _thumbGrip = -1
            Invalidate()
        End If
    End Sub

    Private Sub DragThumb(mouseY As Integer)
        Dim thumb = ThumbBounds()
        If thumb.IsEmpty Then Return
        ScrollToRow(Draw.RowAtThumb(mouseY - _thumbGrip, RowsArea, thumb.Height, Rows.Count - LastFirstRow, Rows.Count))
    End Sub

    Private Sub DrawThumb(g As Graphics)
        Dim thumb = ThumbBounds()
        If Not thumb.IsEmpty Then Draw.ScrollThumb(g, thumb, _isThumbHot, _thumbGrip >= 0)
    End Sub

    ' ---------- Drawing ----------

    Protected Overrides Sub OnCellPainting(e As DataGridViewCellPaintingEventArgs)
        MyBase.OnCellPainting(e)
        If e.Handled OrElse e.ColumnIndex < 0 Then Return
        If e.RowIndex < 0 Then
            DrawHeader(e)
        Else
            DrawCell(e)
            DrawEdges(e)
        End If
        e.Handled = True
    End Sub

    ' A thin line under the row, and a blue mark in front of the chosen one
    Private Sub DrawEdges(e As DataGridViewCellPaintingEventArgs)
        Using pen As New Pen(Theme.Head)
            e.Graphics.DrawLine(pen, e.CellBounds.Left, e.CellBounds.Bottom - 1, e.CellBounds.Right - 1, e.CellBounds.Bottom - 1)
        End Using
        If _hidesSelection OrElse Not e.State.HasFlag(DataGridViewElementStates.Selected) Then Return
        If e.ColumnIndex <> Columns.GetFirstColumn(DataGridViewElementStates.Visible).Index Then Return
        Using brush As New SolidBrush(Theme.Accent)
            e.Graphics.FillRectangle(brush, e.CellBounds.Left, e.CellBounds.Top, Theme.Px(4), e.CellBounds.Height)
        End Using
    End Sub

    Private Shared Sub DrawCell(e As DataGridViewCellPaintingEventArgs)
        If TypeOf e.Value Is StatusValue Then
            Dim status = DirectCast(e.Value, StatusValue)
            e.PaintBackground(e.CellBounds, True)
            If status.Name = "" Then Return
            Dim pill = Draw.PillSize(status.Name)
            Dim space = ContentBounds(e)
            Dim colors = Theme.StatusColors(status.Code)
            ' On the blue of the chosen row, a soft blue or grey label would disappear
            If colors.Back.A > 0 AndAlso e.State.HasFlag(DataGridViewElementStates.Selected) AndAlso e.CellStyle.SelectionBackColor <> Theme.Surface Then colors = New StatusColorPair(Theme.Surface, colors.Text)
            ' In a narrow column it may use the empty room before the next one
            Dim room = space.Width + e.CellStyle.Padding.Right - Theme.Px(2)
            Draw.StatusLabel(e.Graphics, New Rectangle(space.X, space.Y + (space.Height - pill.Height) \ 2, Math.Min(pill.Width, room), pill.Height), status.Name, colors)
        ElseIf TypeOf e.Value Is SignedValue Then
            Dim change = DirectCast(e.Value, SignedValue)
            e.PaintBackground(e.CellBounds, True)
            TextRenderer.DrawText(e.Graphics, change.Text, Theme.BodyStrongFont, ContentBounds(e), If(change.Value < 0, Theme.BadText, Theme.GoodText), Draw.OneLine Or TextFormatFlags.Right)
        ElseIf TypeOf e.Value Is ProductValue Then
            Dim product = DirectCast(e.Value, ProductValue)
            e.PaintBackground(e.CellBounds, True)
            Dim space = ContentBounds(e)
            Dim side = Theme.Px(28)
            Photos.Paint(e.Graphics, New Rectangle(space.X, space.Y + (space.Height - side) \ 2, side, side), product.ImageFile, product.Name)
            Dim textLeft = space.X + side + Theme.Px(10)
            TextRenderer.DrawText(e.Graphics, product.Name, e.CellStyle.Font, New Rectangle(textLeft, space.Y, space.Right - textLeft, space.Height), Theme.Text, Draw.OneLine)
        ElseIf TypeOf e.Value Is ProgressValue Then
            Dim progress = DirectCast(e.Value, ProgressValue)
            e.PaintBackground(e.CellBounds, True)
            Dim space = ContentBounds(e)
            Dim bar As New Rectangle(space.X, space.Y + (space.Height - Theme.Px(8)) \ 2, Math.Min(Theme.Px(80), space.Width \ 2), Theme.Px(8))
            Draw.Progress(e.Graphics, bar, progress.Share)
            Dim textLeft = bar.Right + Theme.Px(8)
            TextRenderer.DrawText(e.Graphics, progress.ToString(), e.CellStyle.Font,
                New Rectangle(textLeft, space.Y, space.Right - textLeft, space.Height), Theme.Text, Draw.OneLine)
        Else
            DrawTextCell(e)
        End If
    End Sub

    ' Drawn here so the title lines up with the cells below, with no lines between columns
    Private Sub DrawHeader(e As DataGridViewCellPaintingEventArgs)
        Dim bounds = e.CellBounds
        Using back As New SolidBrush(Theme.TableHead), pen As New Pen(Theme.Line)
            e.Graphics.FillRectangle(back, bounds)
            e.Graphics.DrawLine(pen, bounds.Left, bounds.Bottom - 1, bounds.Right - 1, bounds.Bottom - 1)
        End Using
        Dim isSorted = _sortColumn <> "" AndAlso Columns(e.ColumnIndex).DataPropertyName = _sortColumn
        Dim alignRight = e.CellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        Dim space = ContentBounds(e)
        Dim words = Convert.ToString(e.Value)
        TextRenderer.DrawText(e.Graphics, words, Theme.SmallStrongFont, space, If(isSorted, Theme.AccentText, If(e.ColumnIndex = _hoverHeader, Theme.Text, Theme.Muted)),
            Draw.OneLine Or If(alignRight, TextFormatFlags.Right, TextFormatFlags.Left))
        If Not isSorted Then Return
        ' Beside the words, in the empty room between two columns
        Dim size = Theme.Px(10)
        Dim wide = Math.Min(space.Width, Draw.Measure(words, Theme.SmallStrongFont).Width)
        Dim left = If(alignRight, space.Right + Theme.Px(1), Math.Min(space.X + wide + Theme.Px(4), bounds.Right - size))
        TextRenderer.DrawText(e.Graphics, If(_isSortedDown, Icons.ChevronDown, Icons.ChevronUp), Theme.WindowIconFont,
            New Rectangle(left, bounds.Y, size, bounds.Height), Theme.AccentText, Draw.OneLine)
    End Sub

    ' Same reason: the standard drawing adds a few pixels of its own beside the text
    Private Shared Sub DrawTextCell(e As DataGridViewCellPaintingEventArgs)
        e.PaintBackground(e.CellBounds, True)
        Dim alignRight = e.CellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        TextRenderer.DrawText(e.Graphics, Convert.ToString(e.FormattedValue), e.CellStyle.Font, ContentBounds(e), e.CellStyle.ForeColor,
            Draw.OneLine Or If(alignRight, TextFormatFlags.Right, TextFormatFlags.Left))
    End Sub

    Private Shared Function ContentBounds(e As DataGridViewCellPaintingEventArgs) As Rectangle
        Dim p = e.CellStyle.Padding
        Return New Rectangle(e.CellBounds.X + p.Left, e.CellBounds.Y, Math.Max(1, e.CellBounds.Width - p.Horizontal), e.CellBounds.Height)
    End Function

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        MyBase.OnPaint(e)
        Dim g = e.Graphics
        If _showPlaceholders Then
            DrawPlaceholders(g)
        ElseIf Rows.Count = 0 AndAlso Not _loading AndAlso _emptyText <> "" Then
            TextRenderer.DrawText(g, _emptyText, Theme.BodyFont, New Rectangle(0, EmptyTop(), Width, Theme.Px(24)), Theme.Muted,
                Draw.OneLine Or TextFormatFlags.HorizontalCenter)
        End If
        DrawThumb(g)
        DrawRoundBorder(g)
    End Sub

    Private Sub DrawPlaceholders(g As Graphics)
        Dim rowSize = Theme.Px(Theme.RowHeight)
        Dim y = ColumnHeadersHeight
        Using surface As New SolidBrush(Theme.Surface), grey As New SolidBrush(Theme.Head)
            g.FillRectangle(surface, 0, y, Width, Height - y)
            g.SmoothingMode = SmoothingMode.AntiAlias
            Dim row = 0
            While y < Height
                For Each column As DataGridViewColumn In Columns
                    If Not column.Visible Then Continue For
                    Dim cell = GetColumnDisplayRectangle(column.Index, True)
                    Dim barWidth = CInt((cell.Width - Theme.Px(24)) * (0.5 + 0.1 * ((row + column.Index) Mod 4)))
                    If barWidth <= 0 Then Continue For
                    Using path = Draw.RoundedPath(New RectangleF(cell.X + Theme.Px(12), y + (rowSize - Theme.Px(12)) \ 2, barWidth, Theme.Px(12)), Theme.Px(4))
                        g.FillPath(grey, path)
                    End Using
                Next
                y += rowSize
                row += 1
            End While
            g.SmoothingMode = SmoothingMode.Default
        End Using
    End Sub

    ' The panel corners, drawn over the cells
    Private Sub DrawRoundBorder(g As Graphics)
        g.SmoothingMode = SmoothingMode.AntiAlias
        Dim radius = Theme.Px(Theme.PanelRadius)
        Dim bounds As New RectangleF(0.5F, 0.5F, Width - 1, Height - Draw.ShadowSize - 1)
        Using path = Draw.RoundedPath(bounds, radius), outside As New GraphicsPath(),
              back As New SolidBrush(If(Parent Is Nothing, Theme.Back, Parent.BackColor)), edge As New Pen(Theme.Line)
            outside.AddRectangle(New RectangleF(-1, -1, Width + 2, Height + 2))
            outside.AddPath(path, False)
            g.FillPath(back, outside)
            ' The shadow only shows around the table, never over its rows
            Dim before = g.Save()
            g.SetClip(outside, CombineMode.Intersect)
            Draw.Shadow(g, ClientRectangle, radius)
            g.Restore(before)
            g.SmoothingMode = SmoothingMode.AntiAlias
            g.DrawPath(edge, path)
        End Using
        g.SmoothingMode = SmoothingMode.Default
    End Sub

    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing Then
            _loadingDelay.Dispose()
            _highlightTimer.Dispose()
            _hint.Dispose()
            StopListening()
        End If
        MyBase.Dispose(disposing)
    End Sub
End Class
