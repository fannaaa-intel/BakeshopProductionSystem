Imports System.Drawing
Imports System.Windows.Forms

''' <summary>The Blueberry theme. The only place in the app that holds a colour, font or size (DESIGN.md sections 2 and 3).</summary>
Public NotInheritable Class Theme

    Private Sub New()
    End Sub

    ' ---------- Colours ----------
    Public Shared ReadOnly Property Side As Color = Hex("#252C55")
    ''' <summary>The bottom of the side menu: Side runs into it.</summary>
    Public Shared ReadOnly Property SideDeep As Color = Hex("#1A1F42")
    Public Shared ReadOnly Property SideText As Color = Hex("#C9CEE6")
    Public Shared ReadOnly Property SideOn As Color = Hex("#3A4480")
    Public Shared ReadOnly Property SideOnText As Color = Hex("#FFFFFF")
    Public Shared ReadOnly Property Mark As Color = Hex("#9DB0FF")
    Public Shared ReadOnly Property Bar As Color = Hex("#FFFFFF")
    Public Shared ReadOnly Property BarText As Color = Hex("#20233A")
    Public Shared ReadOnly Property BarMuted As Color = Hex("#585D78")
    Public Shared ReadOnly Property Accent As Color = Hex("#3B4DAE")
    ''' <summary>The top of a main button and of the initials: it runs into Accent.</summary>
    Public Shared ReadOnly Property AccentLight As Color = Hex("#5468D4")
    Public Shared ReadOnly Property AccentHover As Color = Hex("#303F91")
    Public Shared ReadOnly Property AccentPressed As Color = Hex("#283580")
    Public Shared ReadOnly Property OnAccent As Color = Hex("#FFFFFF")
    Public Shared ReadOnly Property AccentText As Color = Hex("#34459C")
    Public Shared ReadOnly Property Back As Color = Hex("#F3F4FA")
    Public Shared ReadOnly Property Surface As Color = Hex("#FFFFFF")
    Public Shared ReadOnly Property Line As Color = Hex("#D6D9E8")
    Public Shared ReadOnly Property ScrollThumb As Color = Hex("#BFC4DA")
    Public Shared ReadOnly Property InputLine As Color = Hex("#9AA3AC")
    Public Shared ReadOnly Property Head As Color = Hex("#E9EBF6")
    ''' <summary>The band behind table headers.</summary>
    Public Shared ReadOnly Property TableHead As Color = Hex("#F7F8FD")
    Public Shared ReadOnly Property Selected As Color = Hex("#DFE3F7")
    Public Shared ReadOnly Property Track As Color = Hex("#DDE1E5")
    Public Shared ReadOnly Property Text As Color = Hex("#20233A")
    Public Shared ReadOnly Property Muted As Color = Hex("#585D78")
    Public Shared ReadOnly Property DisabledText As Color = Hex("#8B9097")

    ' Bread: only for the tray of buns
    Public Shared ReadOnly Property Crust As Color = Hex("#F2AE49")
    Public Shared ReadOnly Property CrustLight As Color = Hex("#FFD893")

    ' ---------- Colours with a meaning ----------
    Public Shared ReadOnly Property PlannedBack As Color = Hex("#E6E8EB")
    Public Shared ReadOnly Property PlannedText As Color = Hex("#444C55")
    Public Shared ReadOnly Property InProgressBack As Color = Hex("#DCE8F8")
    Public Shared ReadOnly Property InProgressText As Color = Hex("#1D4F8C")
    Public Shared ReadOnly Property CompletedBack As Color = Hex("#DDF0E2")
    Public Shared ReadOnly Property CompletedText As Color = Hex("#1D6135")
    Public Shared ReadOnly Property CancelledBack As Color = Hex("#F6E1DF")
    Public Shared ReadOnly Property CancelledText As Color = Hex("#8F2A22")
    Public Shared ReadOnly Property ExpiringBack As Color = Hex("#FFF0C9")
    Public Shared ReadOnly Property ExpiringText As Color = Hex("#7A4E12")
    Public Shared ReadOnly Property BadBack As Color = Hex("#FDF3F2")
    Public Shared ReadOnly Property BadText As Color = Hex("#B3261E")
    Public Shared ReadOnly Property GoodText As Color = Hex("#1D6B38")

    ' ---------- Fonts ----------
    Private Const Regular As String = "Segoe UI"
    Private Const Semibold As String = "Segoe UI Semibold"

    Public Shared ReadOnly Property LargeNumberFont As New Font(Semibold, 30.0F)
    Public Shared ReadOnly Property PageTitleFont As New Font(Semibold, 15.0F)
    Public Shared ReadOnly Property PanelTitleFont As New Font(Semibold, 14.0F)
    Public Shared ReadOnly Property BodyFont As New Font(Regular, 10.5F)
    Public Shared ReadOnly Property BodyStrongFont As New Font(Semibold, 10.5F)
    Public Shared ReadOnly Property SmallFont As New Font(Regular, 9.75F)
    Public Shared ReadOnly Property SmallStrongFont As New Font(Semibold, 9.75F)
    ''' <summary>The shop name in the side menu.</summary>
    Public Shared ReadOnly Property BrandFont As New Font(Semibold, 12.0F)
    ''' <summary>10 px at 100% scaling: minimize, maximize, close.</summary>
    Public Shared ReadOnly Property WindowIconFont As New Font("Segoe MDL2 Assets", 7.5F)
    ''' <summary>16 px at 100% scaling.</summary>
    Public Shared ReadOnly Property IconFont As New Font("Segoe MDL2 Assets", 12.0F)
    ''' <summary>18 px at 100% scaling.</summary>
    Public Shared ReadOnly Property MenuIconFont As New Font("Segoe MDL2 Assets", 13.5F)

    ''' <summary>40 px at 100% scaling, on empty pages.</summary>
    Public Shared ReadOnly Property LargeIconFont As New Font("Segoe MDL2 Assets", 30.0F)

    ' ---------- Sizes, in pixels at 100% scaling ----------
    Public Const SideWidth As Integer = 216
    ''' <summary>On a small screen the side menu shows icons only.</summary>
    Public Const SideNarrowWidth As Integer = 64
    Public Const WideWindow As Integer = 1200
    Public Const BarHeight As Integer = 56
    Public Const MenuItemHeight As Integer = 44
    ''' <summary>The lines inside a menu group.</summary>
    Public Const MenuChildHeight As Integer = 36
    Public Const ControlHeight As Integer = 36
    Public Const RowHeight As Integer = 41
    Public Const HeaderHeight As Integer = 36
    Public Const PagePadding As Integer = 24
    Public Const Gap As Integer = 16
    Public Const PanelRadius As Integer = 10
    Public Const ButtonRadius As Integer = 8

    ''' <summary>Display scaling of this computer: 1 at 100%, 1.25 at 125%.</summary>
    Public Shared ReadOnly Property ScaleFactor As Single = ReadScale()

    ''' <summary>Turns a size from DESIGN.md into real pixels. Use it when drawing. ScaleOnce does it for the controls of a window or page.</summary>
    Public Shared Function Px(size As Integer) As Integer
        Return CInt(Math.Round(size * ScaleFactor))
    End Function

    ''' <summary>Makes a window or page with all its controls as large as the display setting asks for.
    ''' Call it once, after the last control is added. AutoScaleMode cannot do this here: it would scale in the
    ''' constructor of the base class, when the window is still empty, and everything added later would stay small.</summary>
    Public Shared Sub ScaleOnce(whole As Control)
        If ScaleFactor <> 1.0F Then whole.Scale(New SizeF(ScaleFactor, ScaleFactor))
    End Sub

    ''' <summary>A colour between two theme colours. 0 gives the first, 1 gives the second.</summary>
    Public Shared Function Blend(first As Color, second As Color, amount As Double) As Color
        Dim t = Math.Max(0.0, Math.Min(1.0, amount))
        Return Color.FromArgb(
            CInt(first.R + (CInt(second.R) - first.R) * t),
            CInt(first.G + (CInt(second.G) - first.G) * t),
            CInt(first.B + (CInt(second.B) - first.B) * t))
    End Function

    ''' <summary>Background and text colour for a status or lot state code from the database.</summary>
    Public Shared Function StatusColors(code As String) As StatusColorPair
        Select Case code
            Case "PLANNED" : Return New StatusColorPair(PlannedBack, PlannedText)
            Case "IN_PROGRESS", "CONFIRMED" : Return New StatusColorPair(InProgressBack, InProgressText)
            Case "COMPLETED" : Return New StatusColorPair(CompletedBack, CompletedText)
            Case "CANCELLED", "EXPIRED", "LOW" : Return New StatusColorPair(CancelledBack, CancelledText)
            Case "EXPIRING_SOON" : Return New StatusColorPair(ExpiringBack, ExpiringText)
            Case "OK" : Return New StatusColorPair(Color.Transparent, GoodText)
            Case Else : Return New StatusColorPair(PlannedBack, PlannedText)
        End Select
    End Function

    Private Shared Function Hex(value As String) As Color
        Return ColorTranslator.FromHtml(value)
    End Function

    Private Shared Function ReadScale() As Single
        Using g = Graphics.FromHwnd(IntPtr.Zero)
            Return g.DpiX / 96.0F
        End Using
    End Function
End Class

Public Structure StatusColorPair
    Public ReadOnly Property Back As Color
    Public ReadOnly Property Text As Color

    Public Sub New(back As Color, text As Color)
        Me.Back = back
        Me.Text = text
    End Sub
End Structure
