Imports System.Drawing
Imports System.Drawing.Drawing2D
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

''' <summary>The one table of the app: horizontal lines only, whole row selected, read-only.
''' Draws status pills and progress bars, and has empty, loading and "just changed" states.</summary>
Public Class AppGrid
    Inherits DataGridView

    Private Const HighlightMs As Integer = 2000

    Private ReadOnly _loadingDelay As New Timer With {.Interval = 300}
    Private ReadOnly _highlightTimer As New Timer With {.Interval = 40}
    Private ReadOnly _emptyButton As New AppButton With {.Visible = False, .AutoSize = True}
    Private _emptyText As String = ""
    Private _loading As Boolean
    Private _showPlaceholders As Boolean
    Private _highlighted As DataGridViewRow
    Private _highlightStart As Date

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
        SelectionMode = DataGridViewSelectionMode.FullRowSelect
        RowHeadersVisible = False
        BorderStyle = BorderStyle.None
        CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal
        ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None
        EnableHeadersVisualStyles = False
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        StandardTab = True
        BackgroundColor = Theme.Surface
        GridColor = Theme.Line

        Dim sidePadding = Theme.Px(12)
        ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing
        ColumnHeadersHeight = Theme.Px(Theme.HeaderHeight)
        RowTemplate.Height = Theme.Px(Theme.RowHeight)
        ColumnHeadersDefaultCellStyle = New DataGridViewCellStyle With {
            .BackColor = Theme.Head, .ForeColor = Theme.Text, .Font = Theme.SmallStrongFont,
            .SelectionBackColor = Theme.Head, .SelectionForeColor = Theme.Text,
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

    ' ---------- Columns ----------

    ''' <summary>Adds a text column. The weight shares the width with the other columns.</summary>
    Public Function AddTextColumn(propertyName As String, header As String, weight As Single, Optional format As String = "") As DataGridViewColumn
        Return AddColumn(propertyName, header, weight, format, False)
    End Function

    ''' <summary>Adds a number column, aligned right.</summary>
    Public Function AddNumberColumn(propertyName As String, header As String, weight As Single, Optional format As String = "#,0") As DataGridViewColumn
        Return AddColumn(propertyName, header, weight, format, True)
    End Function

    ''' <summary>Adds a column for a StatusValue (pill) or a ProgressValue (bar and number).</summary>
    Public Function AddDrawnColumn(propertyName As String, header As String, weight As Single) As DataGridViewColumn
        Return AddColumn(propertyName, header, weight, "", False)
    End Function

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
        Return column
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

    ''' <summary>Lights up one row for 2 seconds after a change.</summary>
    Public Sub HighlightRow(rowIndex As Integer)
        If rowIndex < 0 OrElse rowIndex >= Rows.Count Then Return
        ClearHighlight()
        _highlighted = Rows(rowIndex)
        _highlightStart = Date.UtcNow
        FadeHighlight(Me, EventArgs.Empty)
        _highlightTimer.Start()
    End Sub

    Private Sub FadeHighlight(sender As Object, e As EventArgs)
        Dim passed = (Date.UtcNow - _highlightStart).TotalMilliseconds / HighlightMs
        If _highlighted Is Nothing OrElse _highlighted.DataGridView IsNot Me OrElse passed >= 1 Then
            ClearHighlight()
            Return
        End If
        ' Stays bright for the first half, then fades
        Dim strength = 0.6 * Math.Min(1.0, (1 - passed) * 2)
        _highlighted.DefaultCellStyle.BackColor = Theme.Blend(Theme.Surface, Theme.Mark, strength)
        _highlighted.DefaultCellStyle.SelectionBackColor = Theme.Blend(Theme.Selected, Theme.Mark, strength)
    End Sub

    Private Sub ClearHighlight()
        _highlightTimer.Stop()
        If _highlighted IsNot Nothing AndAlso _highlighted.DataGridView Is Me Then
            _highlighted.DefaultCellStyle.BackColor = Color.Empty
            _highlighted.DefaultCellStyle.SelectionBackColor = Color.Empty
        End If
        _highlighted = Nothing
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

    Protected Overrides Sub OnSizeChanged(e As EventArgs)
        MyBase.OnSizeChanged(e)
        If _emptyButton IsNot Nothing Then UpdateEmptyButton()
        Invalidate()
    End Sub

    ' ---------- Drawing ----------

    Protected Overrides Sub OnCellPainting(e As DataGridViewCellPaintingEventArgs)
        MyBase.OnCellPainting(e)
        If e.Handled OrElse e.ColumnIndex < 0 Then Return
        If e.RowIndex < 0 Then
            DrawHeader(e)
            e.Handled = True
            Return
        End If

        If TypeOf e.Value Is StatusValue Then
            Dim status = DirectCast(e.Value, StatusValue)
            e.PaintBackground(e.CellBounds, True)
            Dim pill = Draw.PillSize(status.Name)
            Dim space = ContentBounds(e)
            Draw.Pill(e.Graphics, New Rectangle(space.X, space.Y + (space.Height - pill.Height) \ 2, Math.Min(pill.Width, space.Width), pill.Height),
                status.Name, Theme.StatusColors(status.Code))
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
        e.Handled = True
    End Sub

    ' Drawn here so the title lines up with the cells below, with no lines between columns
    Private Shared Sub DrawHeader(e As DataGridViewCellPaintingEventArgs)
        Dim bounds = e.CellBounds
        Using back As New SolidBrush(Theme.Head), line As New Pen(Theme.Line)
            e.Graphics.FillRectangle(back, bounds)
            e.Graphics.DrawLine(line, bounds.Left, bounds.Bottom - 1, bounds.Right, bounds.Bottom - 1)
        End Using
        Dim alignRight = e.CellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        TextRenderer.DrawText(e.Graphics, Convert.ToString(e.Value), Theme.SmallStrongFont, ContentBounds(e), Theme.Text,
            Draw.OneLine Or If(alignRight, TextFormatFlags.Right, TextFormatFlags.Left))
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
        Return New Rectangle(e.CellBounds.X + p.Left, e.CellBounds.Y, Math.Max(1, e.CellBounds.Width - p.Horizontal), e.CellBounds.Height - 1)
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
        DrawRoundBorder(g)
    End Sub

    Private Sub DrawPlaceholders(g As Graphics)
        Dim rowSize = Theme.Px(Theme.RowHeight)
        Dim y = ColumnHeadersHeight
        Using surface As New SolidBrush(Theme.Surface), grey As New SolidBrush(Theme.Track), line As New Pen(Theme.Line)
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
                g.DrawLine(line, 0, y + rowSize - 1, Width, y + rowSize - 1)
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
        Dim bounds As New RectangleF(0.5F, 0.5F, Width - 1, Height - 1)
        Using path = Draw.RoundedPath(bounds, radius), outside As New GraphicsPath(),
              back As New SolidBrush(If(Parent Is Nothing, Theme.Back, Parent.BackColor)), pen As New Pen(Theme.Line)
            outside.AddRectangle(New RectangleF(-1, -1, Width + 2, Height + 2))
            outside.AddPath(path, False)
            g.FillPath(back, outside)
            g.DrawPath(pen, path)
        End Using
        g.SmoothingMode = SmoothingMode.Default
    End Sub

    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing Then
            _loadingDelay.Dispose()
            _highlightTimer.Dispose()
        End If
        MyBase.Dispose(disposing)
    End Sub
End Class
