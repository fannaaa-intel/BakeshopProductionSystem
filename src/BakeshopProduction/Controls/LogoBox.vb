Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.IO
Imports System.Windows.Forms

''' <summary>A logo from the Images folder, as large as fits, in the middle. Put it on a white surface: the logos have a white background.</summary>
Public Class LogoBox
    Inherits Control

    Private ReadOnly _logo As Image

    Public Sub New(file As String, name As String)
        SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
        SetStyle(ControlStyles.Selectable, False)
        TabStop = False
        AccessibleName = name
        AccessibleRole = AccessibleRole.Graphic
        Try
            ' A copy, so the file is not locked while the window is open
            Using original = Image.FromFile(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", file))
                _logo = New Bitmap(original)
            End Using
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is OutOfMemoryException OrElse TypeOf ex Is ArgumentException
            ' GDI+ says "out of memory" for a file that is not a picture. The name is shown instead.
            AppLog.WriteError($"Read the logo {file}", ex)
        End Try
    End Sub

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        If _logo Is Nothing Then
            TextRenderer.DrawText(e.Graphics, AccessibleName, Theme.PanelTitleFont, ClientRectangle, Theme.Text, Draw.OneLine Or TextFormatFlags.HorizontalCenter)
            Return
        End If
        Dim scale = Math.Min(CSng(Width) / _logo.Width, CSng(Height) / _logo.Height)
        Dim size As New SizeF(_logo.Width * scale, _logo.Height * scale)
        e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic
        e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality
        e.Graphics.DrawImage(_logo, New RectangleF((Width - size.Width) / 2, (Height - size.Height) / 2, size.Width, size.Height))
    End Sub

    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing AndAlso _logo IsNot Nothing Then _logo.Dispose()
        MyBase.Dispose(disposing)
    End Sub
End Class
