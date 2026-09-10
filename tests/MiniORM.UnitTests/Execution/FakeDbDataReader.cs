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

    public override object this[int ordinal] => _rows[_rowIndex][ordinal];
    public override object this[string name] => _rows[_rowIndex][name];

    public override bool GetBoolean(int ordinal) => Convert.ToBoolean(_rows[_rowIndex][ordinal]);
    public override byte GetByte(int ordinal) => Convert.ToByte(_rows[_rowIndex][ordinal]);
    public override long GetBytes(int ordinal, long dataOffset, byte[]? buffer, int bufferOffset, int length) => 0;
    public override char GetChar(int ordinal) => Convert.ToChar(_rows[_rowIndex][ordinal]);
    public override long GetChars(int ordinal, long dataOffset, char[]? buffer, int bufferOffset, int length) => 0;
    public override DateTime GetDateTime(int ordinal) => Convert.ToDateTime(_rows[_rowIndex][ordinal]);
    public override decimal GetDecimal(int ordinal) => Convert.ToDecimal(_rows[_rowIndex][ordinal]);
    public override double GetDouble(int ordinal) => Convert.ToDouble(_rows[_rowIndex][ordinal]);
    public override Type GetFieldType(int ordinal) => _columns[ordinal].DataType;
    public override string GetDataTypeName(int ordinal) => _columns[ordinal].DataType.FullName ?? "Unknown";
    public override float GetFloat(int ordinal) => Convert.ToSingle(_rows[_rowIndex][ordinal]);
    public override Guid GetGuid(int ordinal) => (Guid)_rows[_rowIndex][ordinal];
    public override short GetInt16(int ordinal) => Convert.ToInt16(_rows[_rowIndex][ordinal]);
    public override int GetInt32(int ordinal) => Convert.ToInt32(_rows[_rowIndex][ordinal]);
    public override long GetInt64(int ordinal) => Convert.ToInt64(_rows[_rowIndex][ordinal]);
    public override string GetName(int ordinal) => _columns[ordinal].ColumnName;
    public override int GetOrdinal(string name) => _columns.IndexOf(name);
    public override string GetString(int ordinal) => Convert.ToString(_rows[_rowIndex][ordinal])!;

    public override object GetValue(int ordinal)
    {
        var value = _rows[_rowIndex][ordinal];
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

    public override bool IsDBNull(int ordinal) => _rows[_rowIndex][ordinal] == DBNull.Value;

    public override bool Read()
    {
        _rowIndex++;
        return _rowIndex < _rows.Length;
    }

    public override bool NextResult() => false;

    public override IEnumerator GetEnumerator() => ((IEnumerable)_rows).GetEnumerator();
}
