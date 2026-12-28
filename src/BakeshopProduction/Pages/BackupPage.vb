Imports System.Collections.Generic
Imports System.Diagnostics
Imports System.Drawing
Imports System.IO
Imports System.Linq
Imports System.Threading.Tasks
Imports System.Windows.Forms

''' <summary>Saves the whole database in a file, and brings one back (R13). For administrators only.</summary>
Public Class BackupPage
    Inherits AppPage

    Private Const RestoreWord As String = "RESTORE"

    Private ReadOnly _backups As BackupService
    Private ReadOnly _grid As New AppGrid With {.Dock = DockStyle.Fill, .AccessibleName = "Backups"}
    Private ReadOnly _make As New AppButton With {.Text = "Back up now", .Icon = Icons.Backup, .Kind = ButtonKind.Primary, .AutoSize = True, .Dock = DockStyle.Right}
    Private ReadOnly _open As New AppButton With {.Text = "Open folder", .Icon = Icons.Folder, .AutoSize = True, .Dock = DockStyle.Right}
    Private ReadOnly _restore As New AppButton With {.Text = "Restore this backup", .Icon = Icons.History, .Kind = ButtonKind.Danger, .AutoSize = True, .Dock = DockStyle.Left, .Enabled = False}
    Private _files As New List(Of BackupFile)

    ''' <summary>The data was replaced, so everybody has to sign in again.</summary>
    Public Event Restored()

    Public Sub New(backups As BackupService)
        _backups = backups
        Title = "Backup and restore"
        SuspendLayout()
        Padding = New Padding(24, 20, 24, 20)
        Dim words As New Label With {.Dock = DockStyle.Fill, .TextAlign = ContentAlignment.MiddleLeft, .ForeColor = Theme.Muted, .AutoEllipsis = True, .UseMnemonic = False,
            .Text = $"Backups are saved in {backups.Folder}. Copy them to a USB stick too."}
        Dim top As New Panel With {.Dock = DockStyle.Top, .Height = 52, .Padding = New Padding(0, 0, 0, 16)}
        top.Controls.Add(words)
        top.Controls.Add(_open)
        top.Controls.Add(New Panel With {.Dock = DockStyle.Right, .Width = 12})
        top.Controls.Add(_make)
        Dim bottom As New Panel With {.Dock = DockStyle.Bottom, .Height = 52, .Padding = New Padding(0, 16, 0, 0)}
        bottom.Controls.Add(_restore)
        _grid.AddTextColumn(NameOf(BackupFile.MadeAtText), "Made", 25)
        _grid.AddTextColumn(NameOf(BackupFile.FileName), "File", 50)
        _grid.AddTextNumberColumn(NameOf(BackupFile.SizeText), "Size", 25)
        Controls.Add(_grid)
        Controls.Add(bottom)
        Controls.Add(top)
        ResumeLayout(True)

        _grid.Loading = True
        AddHandler _make.Click, AddressOf OnMake
        AddHandler _open.Click, AddressOf OnOpenFolder
        AddHandler _restore.Click, AddressOf OnRestore
        AddHandler _grid.EmptyActionClick, AddressOf OnMake
    End Sub

    Public Overrides Sub Open(request As PageRequest)
        _grid.Focus()
    End Sub

    Protected Overrides Async Function LoadAsync() As Task
        _files = Await _backups.GetFilesAsync()
        If IsDisposed Then Return
        _grid.Loading = False
        _grid.SetEmptyMessage("No backups yet.", "Back up now")
        _grid.SetRows(_files, AddressOf KeyOf, Function(f) "")
        _restore.Enabled = _files.Count > 0
    End Function

    ' Files have no number. The seconds in their time are enough to tell them apart.
    Private Function KeyOf(file As BackupFile) As Integer
        Return file.FileName.GetHashCode()
    End Function

    Protected Overrides Sub ShowLoadFailed(message As String)
        _grid.Loading = False
        _grid.SetEmptyMessage(message)
    End Sub

    Private Async Sub OnMake(sender As Object, e As EventArgs)
        If _make.Working Then Return
        _make.Working = True
        Try
            Dim made = Await _backups.BackupAsync()
            If IsDisposed Then Return
            Toast.Show(Me, ToastKind.Success, $"Backup {made.FileName} saved")
        Catch ex As Exception
            If Not IsDisposed Then AppErrors.Show(Me, ex, "Make a backup")
        Finally
            If Not IsDisposed Then _make.Working = False
        End Try
        TellDataChanged()
    End Sub

    Private Sub OnOpenFolder(sender As Object, e As EventArgs)
        If Directory.Exists(_backups.Folder) Then
            Process.Start("explorer.exe", $"""{_backups.Folder}""")
        Else
            Toast.Show(Me, ToastKind.Info, "The folder appears after the first backup.")
        End If
    End Sub

    Private Sub OnRestore(sender As Object, e As EventArgs)
        Dim file = TryCast(_grid.CurrentRow?.DataBoundItem, BackupFile)
        If file Is Nothing Then Return
        Dim before As BackupFile = Nothing
        Dim isDone = False
        Using dialog As New AskDialog("Restore a backup",
                $"All data goes back to {file.MadeAtText}. Everything entered after that is replaced. The data of now is saved in a new backup first. " &
                "Nobody else may be working in the system. You will be signed out.",
                "Restore", ButtonKind.Danger, "Restore a backup",
                Async Function(typed)
                    before = Await _backups.RestoreAsync(file)
                End Function, $"Type {RestoreWord} to go on")
            dialog.MustType(RestoreWord)
            isDone = dialog.ShowOver(FindForm()) = DialogResult.OK
        End Using
        If Not isDone Then
            TellDataChanged()
            Return
        End If
        Using dialog As New TellDialog("Backup restored", $"The data of {file.MadeAtText} is back. The data from before is in {before.FileName}. Please sign in again.", "Sign in again")
            dialog.ShowOver(FindForm())
        End Using
        RaiseEvent Restored()
    End Sub
End Class
