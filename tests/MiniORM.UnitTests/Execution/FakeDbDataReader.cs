using System.Collections;
using System.Data;
using System.Data.Common;

namespace MiniORM.UnitTests.Execution;

/// <summary>
/// Fake DbDataReader that reads from a DataRow array.
/// </summary>
internal sealed class FakeDbDataReader : DbDataReader
{
    private readonly DataRow[] _rows;
    private readonly DataColumnCollection _columns;
    private int _rowIndex = -1;

    public FakeDbDataReader(DataRow[] rows, DataColumnCollection columns)
    {
        _rows = rows;
        _columns = columns;
    }

    public override int Depth => 0;
    public override int FieldCount => _columns.Count;
    public override bool HasRows => _rows.Length > 0;
    public override bool IsClosed => false;
    public override int RecordsAffected => _rows.Length;

    public override object this[int ordinal] => GetValue(ordinal);
    public override object this[string name] => _rows[_rowIndex][name];

    public override bool GetBoolean(int ordinal) => Convert.ToBoolean(GetValue(ordinal));
    public override byte GetByte(int ordinal) => Convert.ToByte(GetValue(ordinal));
    public override long GetBytes(int ordinal, long dataOffset, byte[]? buffer, int bufferOffset, int length) => 0;
    public override char GetChar(int ordinal) => Convert.ToChar(GetValue(ordinal));
    public override long GetChars(int ordinal, long dataOffset, char[]? buffer, int bufferOffset, int length) => 0;
    public override DateTime GetDateTime(int ordinal) => Convert.ToDateTime(GetValue(ordinal));
    public override decimal GetDecimal(int ordinal) => Convert.ToDecimal(GetValue(ordinal));
    public override double GetDouble(int ordinal) => Convert.ToDouble(GetValue(ordinal));
    public override Type GetFieldType(int ordinal) => _columns[ordinal].DataType;
    public override string GetDataTypeName(int ordinal) => _columns[ordinal].DataType.FullName ?? "Unknown";
    public override float GetFloat(int ordinal) => Convert.ToSingle(GetValue(ordinal));
    public override Guid GetGuid(int ordinal) => (Guid)GetValue(ordinal);
    public override short GetInt16(int ordinal) => Convert.ToInt16(GetValue(ordinal));
    public override int GetInt32(int ordinal) => Convert.ToInt32(GetValue(ordinal));
    public override long GetInt64(int ordinal) => Convert.ToInt64(GetValue(ordinal));
    public override string GetName(int ordinal) => _columns[ordinal].ColumnName;
    public override int GetOrdinal(string name) => _columns.IndexOf(name);
    public override string GetString(int ordinal) => Convert.ToString(GetValue(ordinal))!;

    public override object GetValue(int ordinal)
    {
        var colName = _columns[ordinal].ColumnName;
        var value = _rows[_rowIndex][colName];
        return value == DBNull.Value ? DBNull.Value : value;
    }

    public override int GetValues(object[] values)
    {
        var count = Math.Min(FieldCount, values.Length);
        for (int i = 0; i < count; i++)
        {
            values[i] = GetValue(i);
        }
        return count;
    }

    public override bool IsDBNull(int ordinal) => GetValue(ordinal) == DBNull.Value;

    public override bool Read()
    {
        _rowIndex++;
        return _rowIndex < _rows.Length;
    }

    public override bool NextResult() => false;

    public override IEnumerator GetEnumerator() => ((IEnumerable)_rows).GetEnumerator();
}
