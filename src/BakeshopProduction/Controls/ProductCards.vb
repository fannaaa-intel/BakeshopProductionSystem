Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Windows.Forms

''' <summary>A small product photo.</summary>
Public Class PhotoBox
    Inherits Control

    Private _file As String = ""

    Public Sub New()
        SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
        SetStyle(ControlStyles.Selectable, False)
        Size = New Size(48, 48)
        AccessibleRole = AccessibleRole.Graphic
    End Sub

    Public Sub SetPhoto(file As String, name As String)
        _file = file
        Text = name
        AccessibleName = name
        Invalidate()
    End Sub

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        e.Graphics.Clear(If(Parent Is Nothing, Theme.Surface, Parent.BackColor))
        Dim side = Math.Min(Width, Height)
        If Text <> "" Then Photos.Paint(e.Graphics, New Rectangle(0, 0, side, side), _file, Text)
    End Sub
End Class

''' <summary>A product in a list: photo, name and code.</summary>
Public Interface IProductCard
    ReadOnly Property CardTitle As String
    ReadOnly Property CardText As String
    ReadOnly Property CardPhoto As String
End Interface

Friend Module ProductCardDrawing
    ' Without this flag, text drawn into a buffer lands in the wrong place
    Private Const InBuffer As TextFormatFlags = Draw.OneLine Or TextFormatFlags.PreserveGraphicsTranslateTransform

    Friend Sub DrawCard(g As Graphics, bounds As Rectangle, card As IProductCard, photoSize As Integer)
        Dim photo As New Rectangle(bounds.X + Theme.Px(10), bounds.Y + (bounds.Height - photoSize) \ 2, photoSize, photoSize)
        Photos.Paint(g, photo, card.CardPhoto, card.CardTitle)
        Dim left = photo.Right + Theme.Px(12)
        Dim middle = bounds.Y + bounds.Height \ 2
        Dim width = bounds.Right - left - Theme.Px(8)
        TextRenderer.DrawText(g, card.CardTitle, Theme.BodyStrongFont, New Rectangle(left, middle - Theme.Px(20), width, Theme.Px(20)), Theme.Text, InBuffer)
        TextRenderer.DrawText(g, card.CardText, Theme.SmallFont, New Rectangle(left, middle, width, Theme.Px(18)), Theme.Muted, InBuffer)
    End Sub
End Module

''' <summary>The product list. Arrow keys work as in any list.</summary>
Public Class ProductListBox
    Inherits ListBox

    Private _hover As Integer = -1
    Private ReadOnly _scroll As New SlimListScroll()

    Protected Overrides ReadOnly Property CreateParams As CreateParams
        Get
            Dim settings = MyBase.CreateParams
            settings.Style = settings.Style And Not SlimListScroll.WindowsScrollBar
            Return settings
        End Get
    End Property

    Protected Overrides Sub OnHandleCreated(e As EventArgs)
        MyBase.OnHandleCreated(e)
        _scroll.AssignHandle(Handle)
    End Sub

    Protected Overrides Sub OnHandleDestroyed(e As EventArgs)
        _scroll.ReleaseHandle()
        MyBase.OnHandleDestroyed(e)
    End Sub

    Public Sub New()
        DrawMode = DrawMode.OwnerDrawFixed
        BorderStyle = BorderStyle.None
        BackColor = Theme.Surface
        IntegralHeight = False
        ItemHeight = Theme.Px(60)
        DoubleBuffered = True
    End Sub

    Protected Overrides Sub OnMouseMove(e As MouseEventArgs)
        MyBase.OnMouseMove(e)
        SetHover(IndexFromPoint(e.Location))
    End Sub

    Protected Overrides Sub OnMouseLeave(e As EventArgs)
        MyBase.OnMouseLeave(e)
        SetHover(-1)
    End Sub

    Private Sub SetHover(index As Integer)
        If index = _hover Then Return
        Dim old = _hover
        _hover = index
        If old >= 0 AndAlso old < Items.Count Then Invalidate(GetItemRectangle(old))
        If index >= 0 AndAlso index < Items.Count Then Invalidate(GetItemRectangle(index))
    End Sub

    Protected Overrides Sub OnDrawItem(e As DrawItemEventArgs)
        If e.Index < 0 OrElse e.Index >= Items.Count Then Return
        ' Drawn beside the screen first, so the list does not flicker
        Using buffer = BufferedGraphicsManager.Current.Allocate(e.Graphics, e.Bounds)
            Dim g = buffer.Graphics
            Using back As New SolidBrush(BackColor)
                g.FillRectangle(back, e.Bounds)
            End Using
            Dim isSelected = (e.State And DrawItemState.Selected) = DrawItemState.Selected
            If isSelected OrElse e.Index = _hover Then
                g.SmoothingMode = SmoothingMode.AntiAlias
                Using path = Draw.RoundedPath(New RectangleF(e.Bounds.X, e.Bounds.Y + 1, e.Bounds.Width - 1, e.Bounds.Height - 3), Theme.Px(Theme.PanelRadius)),
                      brush As New SolidBrush(If(isSelected, Theme.Selected, Theme.Back)), pen As New Pen(Theme.Accent, Theme.Px(2))
                    g.FillPath(brush, path)
                    If isSelected AndAlso Focused AndAlso ShowFocusCues Then g.DrawPath(pen, path)
                End Using
            End If
            DrawCard(g, e.Bounds, DirectCast(Items(e.Index), IProductCard), Theme.Px(40))
            buffer.Render()
        End Using
    End Sub
End Class
