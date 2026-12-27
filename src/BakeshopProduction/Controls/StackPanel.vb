Imports System.Windows.Forms

''' <summary>Parts below each other, as wide as the panel. A hidden part takes no room.
''' (Docked parts would change their order when they are hidden and shown again.)</summary>
Public Class StackPanel
    Inherits TableLayoutPanel

    Public Sub New()
        ColumnCount = 1
        ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        DoubleBuffered = True
    End Sub

    ''' <summary>Adds a part at the bottom. Its height stays as it is, also when it changes later.</summary>
    Public Sub AddPart(part As Control, gapBelow As Integer)
        part.Dock = DockStyle.Fill
        ' Text already starts a few pixels inside its label
        part.Margin = New Padding(If(TypeOf part Is Label, 0, 3), 0, 0, gapBelow)
        RowStyles.Add(New RowStyle(SizeType.AutoSize))
        RowCount = RowStyles.Count
        Controls.Add(part, 0, RowStyles.Count - 1)
    End Sub
End Class
