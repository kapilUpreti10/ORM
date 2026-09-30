using System.Data;
using System.Data.Common;
using MiniORM.Exceptions;
using MiniORM.Providers;
using MiniORM.Transactions;
using Xunit;

namespace MiniORM.IntegrationTests;

public class TransactionTests
{
    private class TestAccount
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public decimal Balance { get; set; }
    }

    private class TransactionalTestDb : ISqlProvider
    {
        private readonly DataTable _table;

        public TransactionalTestDb()
        {
            _table = new DataTable("TestAccount");
            _table.Columns.Add("Id", typeof(int));
            _table.Columns["Id"]!.AutoIncrement = true;
            _table.Columns["Id"]!.AutoIncrementSeed = 1;
            _table.Columns.Add("Name", typeof(string));
            _table.Columns.Add("Balance", typeof(decimal));
        }

        public DataTable Table => _table;

        public string Name => "TransactionalTest";
        public string ParameterPrefix => "@";

        public string QuoteIdentifier(string identifier) => $"[{identifier}]";

        public DbConnection CreateConnection(string connectionString) => new TransactionalConnection(_table);

        public DbParameter CreateParameter(string name, object? value) => new TestDbParameter { ParameterName = name, Value = value ?? DBNull.Value };

        public string GenerateSelect(string table, IReadOnlyList<string> columns, string? whereClause = null, string? orderByClause = null, int? skip = null, int? take = null)
        {
            var sql = $"SELECT {string.Join(", ", columns.Select(QuoteIdentifier))} FROM {QuoteIdentifier(table)}";
            if (!string.IsNullOrWhiteSpace(whereClause))
                sql += $" WHERE {whereClause}";
            return sql;
        }

        public string GenerateInsert(string table, IReadOnlyList<string> columns, IReadOnlyList<string> parameterNames, string? identityColumn = null)
        {
            var quotedColumns = string.Join(", ", columns.Select(QuoteIdentifier));
            var parameters = string.Join(", ", parameterNames);
            return $"INSERT INTO {QuoteIdentifier(table)} ({quotedColumns}) VALUES ({parameters}); SELECT CAST(SCOPE_IDENTITY() AS int)";
        }

        public string GenerateUpdate(string table, IReadOnlyList<string> columns, IReadOnlyList<string> parameterNames, string whereClause, string keyColumn, string keyParameterName)
        {
            var assignments = columns.Zip(parameterNames, (c, p) => $"{QuoteIdentifier(c)} = {p}");
            return $"UPDATE {QuoteIdentifier(table)} SET {string.Join(", ", assignments)} WHERE {QuoteIdentifier(keyColumn)} = {keyParameterName}";
        }

        public string GenerateDelete(string table, string whereClause, string keyColumn, string keyParameterName)
        {
            return $"DELETE FROM {QuoteIdentifier(table)} WHERE {QuoteIdentifier(keyColumn)} = {keyParameterName}";
        }

        public string GenerateInsertMany(string table, IReadOnlyList<string> columns, IReadOnlyList<IReadOnlyList<string>> rowsParameterNames)
        {
            var quotedColumns = string.Join(", ", columns.Select(QuoteIdentifier));
            var valueTuples = rowsParameterNames.Select(row => $"({string.Join(", ", row)})").ToList();
            return $"INSERT INTO {QuoteIdentifier(table)} ({quotedColumns}) VALUES {string.Join(", ", valueTuples)}";
        }

        public string GenerateUpdateMany(string table, IReadOnlyList<string> columns, IReadOnlyList<IReadOnlyList<string>> rowsParameterNames, string keyColumn, IReadOnlyList<string> keyParameterNames)
        {
            var quotedKeyColumn = QuoteIdentifier(keyColumn);
            var assignments = columns.Select((column, columnIndex) =>
            {
                var cases = rowsParameterNames.Select((row, rowIndex) =>
                    $"WHEN {quotedKeyColumn} = {keyParameterNames[rowIndex]} THEN {row[columnIndex]}");
                return $"{QuoteIdentifier(column)} = CASE {string.Join(" ", cases)} ELSE {QuoteIdentifier(column)} END";
            });
            var keyFilter = string.Join(", ", keyParameterNames);
            return $"UPDATE {QuoteIdentifier(table)} SET {string.Join(", ", assignments)} WHERE {quotedKeyColumn} IN ({keyFilter})";
        }

        public string GenerateDeleteMany(string table, string keyColumn, IReadOnlyList<string> keyParameterNames)
        {
            var keyFilter = string.Join(", ", keyParameterNames);
            return $"DELETE FROM {QuoteIdentifier(table)} WHERE {QuoteIdentifier(keyColumn)} IN ({keyFilter})";
        }

        public string GenerateCount(string table, string? whereClause = null) => $"SELECT COUNT(*) FROM {QuoteIdentifier(table)}";
        public string GenerateExists(string table, string whereClause) => $"SELECT CASE WHEN EXISTS (SELECT 1 FROM {QuoteIdentifier(table)} WHERE {whereClause}) THEN 1 ELSE 0 END";
    }

    private class TransactionalConnection : DbConnection
    {
        private readonly DataTable _table;
        private ConnectionState _state = ConnectionState.Closed;

        public TransactionalConnection(DataTable table) => _table = table;

        public override string ConnectionString { get; set; } = "Server=test";
        public override string Database => "TestDb";
        public override string DataSource => "TestServer";
        public override string ServerVersion => "1.0";
        public override ConnectionState State => _state;

        public override void Open() => _state = ConnectionState.Open;
        public override Task OpenAsync(CancellationToken cancellationToken)
        {
            _state = ConnectionState.Open;
            return Task.CompletedTask;
        }

        public override void Close() => _state = ConnectionState.Closed;

        public override void ChangeDatabase(string databaseName) { }

        protected override DbCommand CreateDbCommand() => new TransactionalCommand(_table, this);

        protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel) => new TestDbTransaction(this);
    }

    private class TestDbTransaction : DbTransaction
    {
        private readonly DbConnection _connection;

        public TestDbTransaction(DbConnection connection) => _connection = connection;

        protected override DbConnection DbConnection => _connection;
        public override IsolationLevel IsolationLevel => IsolationLevel.ReadCommitted;

        public override void Commit() { }
        public override void Rollback() { }
    }

    private class TransactionalCommand : DbCommand
    {
        private readonly DataTable _table;
        private readonly DbConnection _connection;

        public TransactionalCommand(DataTable table, DbConnection connection)
        {
            _table = table;
            _connection = connection;
            Parameters = new TestDbParameterCollection();
        }

        public override string CommandText { get; set; } = string.Empty;
        public override int CommandTimeout { get; set; }
        public override CommandType CommandType { get; set; } = CommandType.Text;
        public override bool DesignTimeVisible { get; set; }
        public override UpdateRowSource UpdatedRowSource { get; set; }
        protected override DbConnection? DbConnection { get; set; } = null;
        protected override DbParameterCollection DbParameterCollection => Parameters;
        public new TestDbParameterCollection Parameters { get; }
        protected override DbTransaction? DbTransaction { get; set; }

        public override void Cancel() { }
        public override void Prepare() { }
        protected override DbParameter CreateDbParameter() => new TestDbParameter();

        public override int ExecuteNonQuery()
        {
            if (CommandText.StartsWith("DELETE"))
            {
                var idParam = Parameters.Cast<DbParameter>().FirstOrDefault();
                if (idParam is not null)
                {
                    var idVal = Convert.ToInt32(idParam.Value);
                    var rows = _table.Select($"Id = {idVal}");
                    foreach (var r in rows) _table.Rows.Remove(r);
                    return rows.Length;
                }
            }
            return 1;
        }

        public override object? ExecuteScalar()
        {
            if (CommandText.StartsWith("INSERT"))
            {
                var nameParam = Parameters.Cast<DbParameter>().FirstOrDefault(p => p.ParameterName.Contains("Name"));
                var balParam = Parameters.Cast<DbParameter>().FirstOrDefault(p => p.ParameterName.Contains("Balance"));

                var row = _table.NewRow();
                if (nameParam is not null) row["Name"] = nameParam.Value;
                if (balParam is not null) row["Balance"] = balParam.Value;
                _table.Rows.Add(row);
                return row["Id"];
            }
            return 1;
        }

        protected override DbDataReader ExecuteDbDataReader(CommandBehavior behavior)
        {
            return new TestDataReader(_table);
        }

        protected override Task<DbDataReader> ExecuteDbDataReaderAsync(CommandBehavior behavior, CancellationToken cancellationToken)
        {
            return Task.FromResult<DbDataReader>(new TestDataReader(_table));
        }
    }

    private class TestDataReader : DbDataReader
    {
        private readonly DataTable _table;
        private int _index = -1;

        public TestDataReader(DataTable table) => _table = table;

        public override int FieldCount => _table.Columns.Count;
        public override int Depth => 0;
        public override bool HasRows => _table.Rows.Count > 0;
        public override bool IsClosed => false;
        public override int RecordsAffected => _table.Rows.Count;
        public override System.Collections.IEnumerator GetEnumerator() => new DbEnumerator(this);

        public override bool Read()
        {
            _index++;
            return _index < _table.Rows.Count;
        }

        public override bool NextResult() => false;

        public override string GetName(int ordinal) => _table.Columns[ordinal].ColumnName;
        public override int GetOrdinal(string name) => _table.Columns[name]!.Ordinal;
        public override string GetDataTypeName(int ordinal) => _table.Columns[ordinal].DataType.Name;
        public override Type GetFieldType(int ordinal) => _table.Columns[ordinal].DataType;
        public override object GetValue(int ordinal) => _table.Rows[_index][ordinal];
        public override int GetValues(object[] values)
        {
            int count = Math.Min(values.Length, FieldCount);
            for (int i = 0; i < count; i++) values[i] = GetValue(i);
            return count;
        }

        public override bool IsDBNull(int ordinal) => _table.Rows[_index].IsNull(ordinal);
        public override bool GetBoolean(int ordinal) => Convert.ToBoolean(GetValue(ordinal));
        public override byte GetByte(int ordinal) => Convert.ToByte(GetValue(ordinal));
        public override long GetBytes(int ordinal, long dataOffset, byte[]? buffer, int bufferOffset, int length) => 0;
        public override char GetChar(int ordinal) => Convert.ToChar(GetValue(ordinal));
        public override long GetChars(int ordinal, long dataOffset, char[]? buffer, int bufferOffset, int length) => 0;
        public override Guid GetGuid(int ordinal) => (Guid)GetValue(ordinal);
        public override short GetInt16(int ordinal) => Convert.ToInt16(GetValue(ordinal));
        public override int GetInt32(int ordinal) => Convert.ToInt32(GetValue(ordinal));
        public override long GetInt64(int ordinal) => Convert.ToInt64(GetValue(ordinal));
        public override string GetString(int ordinal) => Convert.ToString(GetValue(ordinal))!;
        public override decimal GetDecimal(int ordinal) => Convert.ToDecimal(GetValue(ordinal));
        public override float GetFloat(int ordinal) => Convert.ToSingle(GetValue(ordinal));
        public override double GetDouble(int ordinal) => Convert.ToDouble(GetValue(ordinal));
        public override DateTime GetDateTime(int ordinal) => Convert.ToDateTime(GetValue(ordinal));
        public override object this[int ordinal] => GetValue(ordinal);
        public override object this[string name] => GetValue(GetOrdinal(name));
    }

    private class TestDbParameter : DbParameter
    {
        public override DbType DbType { get; set; }
        public override ParameterDirection Direction { get; set; }
        public override bool IsNullable { get; set; }
        public override string ParameterName { get; set; } = string.Empty;
        public override string SourceColumn { get; set; } = string.Empty;
        public override bool SourceColumnNullMapping { get; set; }
        public override object? Value { get; set; }
        public override int Size { get; set; }
        public override void ResetDbType() { }
    }

    private class TestDbParameterCollection : DbParameterCollection
    {
        private readonly List<DbParameter> _list = new();

        public override int Count => _list.Count;
        public override object SyncRoot => this;

        public override void AddRange(Array values)
        {
            foreach (var item in values) Add(item!);
        }

        public override int Add(object value)
        {
            _list.Add((DbParameter)value);
            return _list.Count - 1;
        }

        public override void Clear() => _list.Clear();
        public override bool Contains(object value) => _list.Contains((DbParameter)value);
        public override bool Contains(string value) => _list.Any(p => p.ParameterName == value);
        public override int IndexOf(object value) => _list.IndexOf((DbParameter)value);
        public override int IndexOf(string value) => _list.FindIndex(p => p.ParameterName == value);
        public override void Insert(int index, object value) => _list.Insert(index, (DbParameter)value);
        public override void Remove(object value) => _list.Remove((DbParameter)value);
        public override void RemoveAt(int index) => _list.RemoveAt(index);
        public override void RemoveAt(string value) => _list.RemoveAll(p => p.ParameterName == value);
        public override void CopyTo(Array array, int index) => ((System.Collections.ICollection)_list).CopyTo(array, index);
        public override System.Collections.IEnumerator GetEnumerator() => _list.GetEnumerator();
        protected override DbParameter GetParameter(int index) => _list[index];
        protected override DbParameter GetParameter(string parameterName) => _list.First(p => p.ParameterName == parameterName);
        protected override void SetParameter(int index, DbParameter value) => _list[index] = value;
        protected override void SetParameter(string parameterName, DbParameter value)
        {
            var idx = IndexOf(parameterName);
            if (idx >= 0) _list[idx] = value;
        }
    }

    [Fact]
    public void Transaction_SuccessfulExecution_CommitsAndPersistsData()
    {
        var provider = new TransactionalTestDb();
        using var db = new Database("Server=test", provider);

        db.Transaction(() =>
        {
            db.Insert(new TestAccount { Name = "Alice", Balance = 100m });
            db.Insert(new TestAccount { Name = "Bob", Balance = 200m });
        });

        Assert.Equal(2, provider.Table.Rows.Count);
    }

    [Fact]
    public void Transaction_ExceptionInBlock_RollsBack()
    {
        var provider = new TransactionalTestDb();
        using var db = new Database("Server=test", provider);

        Assert.Throws<InvalidOperationException>(() =>
        {
            db.Transaction(() =>
            {
                db.Insert(new TestAccount { Name = "Alice", Balance = 100m });
                throw new InvalidOperationException("Simulation failure.");
            });
        });

        Assert.Null(db.CurrentTransaction);
    }

    [Fact]
    public async Task TransactionAsync_SuccessfulExecution_CommitsAndPersistsData()
    {
        var provider = new TransactionalTestDb();
        using var db = new Database("Server=test", provider);

        await db.TransactionAsync(async () =>
        {
            await db.InsertAsync(new TestAccount { Name = "Charlie", Balance = 300m });
            await Task.CompletedTask;
        });

        Assert.Equal(1, provider.Table.Rows.Count);
    }

    [Fact]
    public async Task BeginTransactionAsync_ManualCommit_Succeeds()
    {
        var provider = new TransactionalTestDb();
        using var db = new Database("Server=test", provider);

        await using (var scope = await db.BeginTransactionAsync())
        {
            await db.InsertAsync(new TestAccount { Name = "Dave", Balance = 400m });
            await scope.CommitAsync();
        }

        Assert.Null(db.CurrentTransaction);
        Assert.Equal(1, provider.Table.Rows.Count);
    }
}