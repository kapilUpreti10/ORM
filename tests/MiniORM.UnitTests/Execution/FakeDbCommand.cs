using System.Data;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

namespace MiniORM.UnitTests.Execution;

/// <summary>
/// Fake DbCommand that parses basic SQL (SELECT, WHERE, ORDER BY, OFFSET/FETCH, COUNT,
/// EXISTS, INSERT, UPDATE, DELETE) and applies it against an in-memory DataTable.
/// </summary>
internal sealed partial class FakeDbCommand : DbCommand
{
    private readonly FakeDbConnection _connection;
    private readonly DataTable _dataTable;
    private string _commandText = string.Empty;

    public FakeDbCommand(FakeDbConnection connection, DataTable dataTable)
    {
        _connection = connection;
        _dataTable = dataTable;
        DbParameterCollection = new FakeDbParameterCollection();
    }

    [AllowNull]
    public override string CommandText
    {
        get => _commandText;
        set => _commandText = value ?? string.Empty;
    }

    public override int CommandTimeout { get; set; }
    public override CommandType CommandType { get; set; }
    public override bool DesignTimeVisible { get; set; }
    public override UpdateRowSource UpdatedRowSource { get; set; }
    protected override DbConnection? DbConnection { get => _connection; set { } }
    protected override DbParameterCollection DbParameterCollection { get; }
    protected override DbTransaction? DbTransaction { get; set; }

    public override void Cancel() { }
    public override void Prepare() { }

    public override int ExecuteNonQuery()
    {
        var text = _commandText.ToUpperInvariant();

        if (text.Contains("DELETE"))
        {
            return ExecuteDelete();
        }

        if (text.Contains("UPDATE"))
        {
            return ExecuteUpdate();
        }

        if (text.Contains("INSERT"))
        {
            ExecuteInsertAndGetIdentity();
            return 1;
        }

        return 0;
    }

    public override object? ExecuteScalar()
    {
        var text = _commandText.ToUpperInvariant();

        if (text.Contains("INSERT"))
        {
            return ExecuteInsertAndGetIdentity();
        }

        if (text.Contains("COUNT(*)"))
        {
            return ExecuteCountQuery();
        }

        if (text.Contains("EXISTS"))
        {
            return ExecuteExistsQuery();
        }

        return null;
    }

    private object? ExecuteInsertAndGetIdentity()
    {
        var match = InsertColumnsValuesRegex().Match(_commandText);
        if (!match.Success)
        {
            return null;
        }

        var columns = match.Groups[1].Value
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(c => c.Trim().Trim('[', ']'))
            .ToList();
        var values = match.Groups[2].Value
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(v => v.Trim())
            .ToList();

        var row = _dataTable.NewRow();
        for (int i = 0; i < columns.Count && i < values.Count; i++)
        {
            var column = _dataTable.Columns[columns[i]];
            if (column is null)
            {
                continue;
            }

            row[column] = ConvertParamValue(GetParameterValue(values[i]), column.DataType);
        }

        // Identity column is the table column not present in the insertion list.
        object? identity = null;
        var identityColumn = _dataTable.Columns.Cast<DataColumn>()
            .FirstOrDefault(c => !columns.Contains(c.ColumnName, StringComparer.OrdinalIgnoreCase));

        if (identityColumn is not null)
        {
            int maxValue = 0;
            foreach (DataRow existingRow in _dataTable.Rows)
            {
                var current = existingRow[identityColumn];
                if (current is not null && current != DBNull.Value)
                {
                    maxValue = Math.Max(maxValue, Convert.ToInt32(current));
                }
            }

            identity = maxValue + 1;
            row[identityColumn] = identity;
        }

        _dataTable.Rows.Add(row);
        _dataTable.AcceptChanges();
        return identity;
    }

    private int ExecuteUpdate()
    {
        var rows = ApplyWhereClause();
        var assignments = ParseSetAssignments();

        foreach (var row in rows)
        {
            foreach (var (column, paramName) in assignments)
            {
                var dataColumn = _dataTable.Columns[column];
                if (dataColumn is null)
                {
                    continue;
                }

                row[dataColumn] = ConvertParamValue(GetParameterValue(paramName), dataColumn.DataType);
            }
        }

        _dataTable.AcceptChanges();
        return rows.Length;
    }

    private int ExecuteDelete()
    {
        var rows = ApplyWhereClause();
        foreach (var row in rows)
        {
            row.Delete();
        }

        _dataTable.AcceptChanges();
        return rows.Length;
    }

    private List<(string Column, string ParamName)> ParseSetAssignments()
    {
        var setMatch = SetClauseRegex().Match(_commandText);
        if (!setMatch.Success)
        {
            return new List<(string, string)>();
        }

        var assignments = new List<(string, string)>();
        var parts = setMatch.Groups[1].Value
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        foreach (var part in parts)
        {
            var comparison = ComparisonRegex().Match(part);
            if (!comparison.Success)
            {
                continue;
            }

            var column = comparison.Groups[1].Value.Trim().Trim('[', ']');
            var paramName = comparison.Groups[3].Value.Trim();
            assignments.Add((column, paramName));
        }

        return assignments;
    }

    private static object ConvertParamValue(object? value, Type dataType)
    {
        if (value is null || value is DBNull)
        {
            return DBNull.Value;
        }

        var underlyingType = Nullable.GetUnderlyingType(dataType) ?? dataType;
        if (underlyingType.IsInstanceOfType(value))
        {
            return value;
        }

        return Convert.ChangeType(value, underlyingType);
    }

    protected override DbDataReader ExecuteDbDataReader(CommandBehavior behavior)
    {
        var rows = ExecuteSelectQuery();
        var columns = GetProjectedColumns();
        return new FakeDbDataReader(rows, columns);
    }

    private DataColumnCollection GetProjectedColumns()
    {
        var match = SelectColumnsRegex().Match(_commandText);
        if (!match.Success)
        {
            return _dataTable.Columns;
        }

        var selectList = match.Groups[1].Value.Trim();
        if (selectList.Equals("*", StringComparison.OrdinalIgnoreCase) ||
            selectList.StartsWith("COUNT(", StringComparison.OrdinalIgnoreCase) ||
            selectList.StartsWith("CASE", StringComparison.OrdinalIgnoreCase))
        {
            return _dataTable.Columns;
        }

        var colNames = selectList.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(c => c.Trim('[', ']'))
            .ToList();

        var tempTable = new DataTable();
        foreach (var colName in colNames)
        {
            if (_dataTable.Columns.Contains(colName))
            {
                var existing = _dataTable.Columns[colName]!;
                tempTable.Columns.Add(existing.ColumnName, existing.DataType);
            }
        }

        return tempTable.Columns.Count > 0 ? tempTable.Columns : _dataTable.Columns;
    }

    private int ExecuteCountQuery()
    {
        var rows = ApplyWhereClause();
        return rows.Length;
    }

    private int ExecuteExistsQuery()
    {
        var rows = ApplyWhereClause();
        return rows.Length > 0 ? 1 : 0;
    }

    private DataRow[] ExecuteSelectQuery()
    {
        var rows = ApplyWhereClause();
        rows = ApplyOrderBy(rows);
        rows = ApplyOffsetFetch(rows);
        return rows;
    }

    private DataRow[] ApplyWhereClause()
    {
        var existsMatch = ExistsConditionRegex().Match(_commandText);
        if (existsMatch.Success)
        {
            return ApplyFilter(existsMatch.Groups[1].Value.Trim());
        }

        var whereMatch = WhereClauseRegex().Match(_commandText);
        if (!whereMatch.Success)
        {
            return _dataTable.Select();
        }

        return ApplyFilter(whereMatch.Groups[1].Value.Trim());
    }

    private DataRow[] ApplyFilter(string whereClause)
    {
        var filterExpression = ConvertToFilterExpression(whereClause);

        if (string.IsNullOrEmpty(filterExpression))
        {
            return _dataTable.Select();
        }

        return _dataTable.Select(filterExpression);
    }

    private DataRow[] ApplyOrderBy(DataRow[] rows)
    {
        var orderMatch = OrderByClauseRegex().Match(_commandText);
        if (!orderMatch.Success)
        {
            return rows;
        }

        var orderClause = orderMatch.Groups[1].Value.Trim();
        var parts = orderClause.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var sortExpressions = new List<string>();

        foreach (var part in parts)
        {
            var tokens = part.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var column = tokens[0].Trim('[', ']');

            if (tokens.Length >= 2 && tokens[1].Equals("DESC", StringComparison.OrdinalIgnoreCase))
            {
                sortExpressions.Add($"{column} DESC");
            }
            else
            {
                sortExpressions.Add($"{column} ASC");
            }
        }

        if (sortExpressions.Count == 0)
        {
            return rows;
        }

        var sort = string.Join(", ", sortExpressions);
        var table = rows.CopyToDataTable();
        var sortedRows = table.Select(null, sort);
        return sortedRows;
    }

    private DataRow[] ApplyOffsetFetch(DataRow[] rows)
    {
        var offsetMatch = OffsetRegex().Match(_commandText);
        var skip = offsetMatch.Success ? int.Parse(offsetMatch.Groups[1].Value) : 0;

        var fetchMatch = FetchRegex().Match(_commandText);
        if (fetchMatch.Success)
        {
            var take = int.Parse(fetchMatch.Groups[1].Value);
            return rows.Skip(skip).Take(take).ToArray();
        }

        if (offsetMatch.Success)
        {
            return rows.Skip(skip).ToArray();
        }

        return rows;
    }

    private string ConvertToFilterExpression(string whereClause)
    {
        var conditions = whereClause.Split("AND", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var filters = new List<string>();

        foreach (var condition in conditions)
        {
            var trimmed = condition.Trim('(', ')', ' ');
            var filter = ConvertSingleCondition(trimmed);
            if (!string.IsNullOrEmpty(filter))
            {
                filters.Add(filter);
            }
        }

        return filters.Count > 0 ? string.Join(" AND ", filters) : string.Empty;
    }

    private string ConvertSingleCondition(string condition)
    {
        var match = ComparisonRegex().Match(condition);
        if (!match.Success) return string.Empty;

        var column = match.Groups[1].Value.Trim('[', ']');
        var op = match.Groups[2].Value.Trim();
        var rawValue = match.Groups[3].Value.Trim();

        var paramName = rawValue;
        var paramValue = GetParameterValue(paramName);

        var col = _dataTable.Columns[column];
        if (col == null) return string.Empty;

        if (paramValue == DBNull.Value || paramValue == null)
        {
            return op == "=" ? $"{column} IS NULL" : $"{column} IS NOT NULL";
        }

        if (col.DataType == typeof(string))
        {
            var strValue = Convert.ToString(paramValue)?.Replace("'", "''") ?? "";
            return op switch
            {
                "=" => $"{column} = '{strValue}'",
                "<>" => $"{column} <> '{strValue}'",
                "!=" => $"{column} <> '{strValue}'",
                _ => $"{column} = '{strValue}'"
            };
        }

        if (col.DataType == typeof(int))
        {
            var intVal = Convert.ToInt32(paramValue);
            return op switch
            {
                "=" => $"{column} = {intVal}",
                "<>" => $"{column} <> {intVal}",
                "!=" => $"{column} <> {intVal}",
                ">" => $"{column} > {intVal}",
                ">=" => $"{column} >= {intVal}",
                "<" => $"{column} < {intVal}",
                "<=" => $"{column} <= {intVal}",
                _ => $"{column} = {intVal}"
            };
        }

        var genericValue = Convert.ToString(paramValue) ?? "";
        return $"{column} = '{genericValue}'";
    }

    private object? GetParameterValue(string paramName)
    {
        foreach (DbParameter param in DbParameterCollection)
        {
            var cleanName = paramName.TrimStart('@');
            if (param.ParameterName.TrimStart('@').Equals(cleanName, StringComparison.OrdinalIgnoreCase))
            {
                return param.Value;
            }
        }
        return null;
    }

    protected override DbParameter CreateDbParameter()
    {
        return new FakeDbParameter();
    }

    [GeneratedRegex(@"EXISTS\s*\(\s*SELECT\s+1\s+FROM\s+[^\s]+\s+WHERE\s+(.+?)\s*\)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex ExistsConditionRegex();

    [GeneratedRegex(@"WHERE\s+(.+?)(?:\s+ORDER\s+BY|\s+OFFSET|\s*$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex WhereClauseRegex();

    [GeneratedRegex(@"ORDER\s+BY\s+(.+?)(?:\s+OFFSET|$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex OrderByClauseRegex();

    [GeneratedRegex(@"OFFSET\s+\d+\s+ROWS\s+FETCH\s+NEXT\s+(\d+)\s+ROWS\s+ONLY", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex FetchRegex();

    [GeneratedRegex(@"OFFSET\s+(\d+)\s+ROWS", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex OffsetRegex();

    [GeneratedRegex(@"^(.+?)\s*(=|<>|!=|>=|<=|>|<)\s*(.+)$", RegexOptions.Compiled)]
    private static partial Regex ComparisonRegex();

    [GeneratedRegex(@"INSERT\s+INTO\s+[^\s]+\s*\((.+?)\)\s*VALUES\s*\((.+?)\)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex InsertColumnsValuesRegex();

    [GeneratedRegex(@"SET\s+(.+?)\s+WHERE\s+", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex SetClauseRegex();

    [GeneratedRegex(@"SELECT\s+(.+?)\s+FROM", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex SelectColumnsRegex();
}
