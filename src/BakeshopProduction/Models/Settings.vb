Imports System.Collections.Generic

''' <summary>A person in the user list. Never holds the password or its hash.</summary>
Public Class UserRow
    Public Property UserId As Integer
    Public Property Username As String = ""
    Public Property FullName As String = ""
    Public Property RoleId As Integer
    Public Property RoleName As String = ""
    Public Property IsActive As Boolean
    Public Property CreatedAt As Date
    Public Property LastSignIn As Date?

    Public ReadOnly Property Status As StatusValue
        Get
            Return If(IsActive, New StatusValue("COMPLETED", "Active"), New StatusValue("PLANNED", "Switched off"))
        End Get
    End Property

    Public ReadOnly Property LastSignInText As String
        Get
            Return If(LastSignIn.HasValue, Display.DateAndTime(LastSignIn.Value), "Never")
        End Get
    End Property
End Class

Public Class CompanyInfo
    Public Property ShopName As String = ""
    Public Property Address As String = ""
    Public Property ContactNo As String = ""
    Public Property Email As String = ""
End Class

''' <summary>One row of v_system_log.</summary>
Public Class LogRow
    ''' <summary>The same line always has the same key, for example "order-12".</summary>
    Public Property Key As String = ""
    Public Property HappenedAt As Date
    Public Property Kind As String = ""
    Public Property Person As String = ""
    Public Property Action As String = ""
    Public Property Detail As String = ""

    Public ReadOnly Property HappenedAtText As String
        Get
            Return Display.DateAndTime(HappenedAt)
        End Get
    End Property
End Class

''' <summary>The newest log rows that match, and how many match in all.</summary>
Public Class LogList
    Public Property Rows As New List(Of LogRow)
    Public Property Total As Integer
End Class

Public Class BackupFile
    Public Property FullPath As String = ""
    Public Property MadeAt As Date
    Public Property Bytes As Long

    Public ReadOnly Property FileName As String
        Get
            Return IO.Path.GetFileName(FullPath)
        End Get
    End Property

    Public ReadOnly Property MadeAtText As String
        Get
            Return Display.DateAndTime(MadeAt)
        End Get
    End Property

    Public ReadOnly Property SizeText As String
        Get
            Return Display.Quantity(CDec(Math.Ceiling(Bytes / 1024.0)), 0) & " KB"
        End Get
    End Property
End Class
