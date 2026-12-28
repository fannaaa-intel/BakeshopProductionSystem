Imports System.Collections.Generic
Imports System.Data
Imports System.Data.Common
Imports System.Threading.Tasks
Imports MySqlConnector

''' <summary>Runs views and stored procedures for the repositories. Opens and closes a connection each time.</summary>
Public Class Database
    Private Const LockWaitTimeout As Integer = 1205
    Private Const Deadlock As Integer = 1213

    Private ReadOnly _connectionString As String

    Public Sub New(connectionString As String)
        _connectionString = connectionString
        Dim parts As New MySqlConnectionStringBuilder(connectionString)
        Name = parts.Database
        Server = parts.Server
        Port = CInt(parts.Port)
    End Sub

    ' The backup needs to know which database it is
    Public ReadOnly Property Name As String
    Public ReadOnly Property Server As String
    Public ReadOnly Property Port As Integer

    ''' <summary>Reads rows and turns each one into an object.</summary>
    Public Function QueryAsync(Of T)(sql As String, addParameters As Action(Of MySqlParameterCollection), map As Func(Of DbDataReader, T)) As Task(Of List(Of T))
        Return RunAsync(
            Async Function(connection)
                Dim rows As New List(Of T)
                Using command As New MySqlCommand(sql, connection)
                    addParameters?.Invoke(command.Parameters)
                    Using reader = Await command.ExecuteReaderAsync().ConfigureAwait(False)
                        While Await reader.ReadAsync().ConfigureAwait(False)
                            rows.Add(map(reader))
                        End While
                    End Using
                End Using
                Return rows
            End Function)
    End Function

    ''' <summary>Runs one stored procedure. Returns the value of its OUT parameter, or Nothing if it has none.</summary>
    Public Function CallAsync(procedureName As String, addParameters As Action(Of MySqlParameterCollection)) As Task(Of Object)
        Return RunAsync(
            Async Function(connection)
                Using command As New MySqlCommand(procedureName, connection) With {.CommandType = CommandType.StoredProcedure}
                    addParameters(command.Parameters)
                    Await command.ExecuteNonQueryAsync().ConfigureAwait(False)
                    For Each parameter As MySqlParameter In command.Parameters
                        If parameter.Direction = ParameterDirection.Output Then Return parameter.Value
                    Next
                    Return Nothing
                End Using
            End Function)
    End Function

    ' If two people lock the same stock, the database stops one of them and undoes its work.
    ' Trying once more is safe, because each procedure is all or nothing.
    Private Async Function RunAsync(Of T)(work As Func(Of MySqlConnection, Task(Of T))) As Task(Of T)
        Dim isRetry = False
        Do
            Try
                Using connection As New MySqlConnection(_connectionString)
                    Await connection.OpenAsync().ConfigureAwait(False)
                    Return Await work(connection).ConfigureAwait(False)
                End Using
            Catch ex As MySqlException When ex.SqlState = "45000"
                Throw New BusinessException(ex.Message, ex)
            Catch ex As MySqlException When Not isRetry AndAlso (ex.Number = Deadlock OrElse ex.Number = LockWaitTimeout)
                isRetry = True
            End Try
        Loop
    End Function
End Class
