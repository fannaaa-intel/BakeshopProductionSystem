Imports System.Collections.Generic
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.IO
Imports System.Windows.Forms

''' <summary>Product photos from the Images folder. Each one is read once and kept in the size that is needed.</summary>
Public NotInheritable Class Photos
    Private Shared ReadOnly Cache As New Dictionary(Of String, Bitmap)

    Private Sub New()
    End Sub

    ''' <summary>Draws the photo with round corners, or the first letter of the name if there is none.</summary>
    Public Shared Sub Paint(g As Graphics, bounds As Rectangle, file As String, name As String)
        Dim old = g.SmoothingMode
        g.SmoothingMode = SmoothingMode.AntiAlias
        Dim photo = Load(file, bounds.Width)
        Using path = Draw.RoundedPath(New RectangleF(bounds.X, bounds.Y, bounds.Width - 1, bounds.Height - 1), Theme.Px(Theme.ButtonRadius))
            If photo Is Nothing Then
                Using brush As New SolidBrush(Theme.Selected)
                    g.FillPath(brush, path)
                End Using
                Dim letter = If(String.IsNullOrEmpty(name), "", name.Substring(0, 1).ToUpperInvariant())
                TextRenderer.DrawText(g, letter, Theme.PanelTitleFont, bounds, Theme.AccentText, Draw.OneLine Or TextFormatFlags.HorizontalCenter)
            Else
                Using brush As New TextureBrush(photo)
                    brush.TranslateTransform(bounds.X, bounds.Y)
                    g.FillPath(brush, path)
                End Using
            End If
        End Using
        g.SmoothingMode = old
    End Sub

    Private Shared Function Load(file As String, size As Integer) As Bitmap
        If String.IsNullOrEmpty(file) OrElse size <= 0 Then Return Nothing
        Dim key = $"{file}|{size}"
        Dim found As Bitmap = Nothing
        If Cache.TryGetValue(key, found) Then Return found
        Try
            ' Only the file name: the database cannot point to another folder
            Dim fullPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", Path.GetFileName(file))
            If IO.File.Exists(fullPath) Then
                Using original = Image.FromFile(fullPath)
                    found = New Bitmap(size, size)
                    Using g = Graphics.FromImage(found)
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality
                        Dim side = Math.Min(original.Width, original.Height)
                        g.DrawImage(original, New Rectangle(0, 0, size, size),
                            New Rectangle((original.Width - side) \ 2, (original.Height - side) \ 2, side, side), GraphicsUnit.Pixel)
                    End Using
                End Using
            End If
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is OutOfMemoryException OrElse TypeOf ex Is ArgumentException
            ' GDI+ says "out of memory" for a file that is not a picture. The letter is shown instead.
            AppLog.WriteError($"Read the photo {file}", ex)
        End Try
        Cache(key) = found
        Return found
    End Function
End Class
