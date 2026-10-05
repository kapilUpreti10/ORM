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
    private int _insertRowCount;

    private int InsertRowCount => _insertRowCount;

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

        if (text.Contains("CREATE TABLE"))
        {
            return ExecuteCreateTable();
        }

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
            return ExecuteInsertAndGetIdentity() is null ? 0 : InsertRowCount;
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

    private int ExecuteCreateTable()
    {
        var match = CreateTableRegex().Match(_commandText);
        if (!match.Success)
        {
            return 0;
        }

        var columnList = match.Groups["columns"].Value;
        var createdCount = 0;

        foreach (var definition in SplitColumnDefinitions(columnList))
        {
            var parts = definition.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (parts.Length < 2)
            {
                continue;
            }

            var columnName = parts[0].Trim('[', ']');
            var sqlType = parts[1].ToUpperInvariant();

            if (_dataTable.Columns.Contains(columnName))
            {
                continue;
            }

            _dataTable.Columns.Add(columnName, MapSqlTypeToClrType(sqlType));
            createdCount++;
        }

        return createdCount;
    }

    private static List<string> SplitColumnDefinitions(string columnList)
    {
        var definitions = new List<string>();
        var current = new System.Text.StringBuilder();
        var depth = 0;

        foreach (var character in columnList)
        {
            if (character == '(')
            {
                depth++;
            }
            else if (character == ')')
            {
                depth--;
            }

            if (character == ',' && depth == 0)
            {
                AddDefinition();
                continue;
            }

            current.Append(character);
        }

        AddDefinition();
        return definitions;

        void AddDefinition()
        {
            var value = current.ToString().Trim();
            if (value.Length > 0)
            {
                definitions.Add(value);
            }

            current.Clear();
        }
    }

    private static Type MapSqlTypeToClrType(string sqlType)
    {
        var baseType = sqlType.Split('(')[0].Trim();

        return baseType switch
        {
            "INT" or "IDENTITY" => typeof(int),
            "BIGINT" => typeof(long),
            "SMALLINT" => typeof(short),
            "TINYINT" => typeof(byte),
            "BIT" => typeof(bool),
            "DECIMAL" or "NUMERIC" => typeof(decimal),
            "FLOAT" => typeof(double),
            "REAL" => typeof(float),
            "NVARCHAR" or "VARCHAR" or "NCHAR" or "CHAR" or "TEXT" => typeof(string),
            "UNIQUEIDENTIFIER" => typeof(Guid),
            "DATETIME2" or "DATETIME" => typeof(DateTime),
            "DATETIMEOFFSET" => typeof(DateTimeOffset),
            "TIME" => typeof(TimeSpan),
            "VARBINARY" or "BINARY" or "IMAGE" => typeof(byte[]),
            _ => typeof(string)
        };
    }

    private object? ExecuteInsertAndGetIdentity()
    {
        _insertRowCount = 0;
        var match = InsertColumnsValuesRegex().Match(_commandText);
        if (!match.Success)
        {
            return null;
        }

        var columns = match.Groups[1].Value
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(c => c.Trim().Trim('[', ']'))
            .ToList();

        // Identity column is the table column not present in the insertion list.
        var identityColumn = _dataTable.Columns.Cast<DataColumn>()
            .FirstOrDefault(c => !columns.Contains(c.ColumnName, StringComparer.OrdinalIgnoreCase));

        var valueTuples = ParseValueTupleRows(match.Groups["values"].Value);
        if (valueTuples.Count == 0)
        {
            return null;
        }

        var identityValues = new List<object?>();
        object? lastIdentity = null;

        foreach (var values in valueTuples)
        {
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

            object? identity = null;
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

            identityValues.Add(identity);
            lastIdentity = identity;
            _dataTable.Rows.Add(row);
            _insertRowCount++;
        }

        _dataTable.AcceptChanges();
        return lastIdentity;
    }

    /// <summary>
    /// Splits an INSERT VALUES body into one row of parameter names per value tuple.
    /// Handles the multi-row form: <c>(@p0_A, @p0_B), (@p1_A, @p1_B)</c>.
    /// </summary>
    private static List<List<string>> ParseValueTupleRows(string valuesBody)
    {
        var rows = new List<List<string>>();
        var depth = 0;
        var current = new List<string>();
        var buffer = new System.Text.StringBuilder();

        foreach (var ch in valuesBody)
        {
            switch (ch)
            {
                case '(':
                    if (depth == 0 && buffer.Length == 0 && current.Count == 0)
                    {
                        depth = 1;
                        continue;
                    }
                    buffer.Append(ch);
                    break;
                case ')':
                    if (depth == 1)
                    {
                        current.Add(buffer.ToString().Trim());
                        buffer.Clear();
                        rows.Add(current);
                        current = new List<string>();
                        depth = 0;
                        continue;
                    }
                    buffer.Append(ch);
                    break;
                case ',' when depth == 1:
                    current.Add(buffer.ToString().Trim());
                    buffer.Clear();
                    break;
                default:
                    if (depth == 1)
                    {
                        buffer.Append(ch);
                    }
                    break;
            }
        }

        return rows;
    }

    private int ExecuteUpdate()
    {
        var rows = ApplyWhereClause();
        var caseAssignments = ParseCaseAssignments();

        if (caseAssignments.Count > 0)
        {
            return ExecuteBatchedCaseUpdate(rows, caseAssignments);
        }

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

    private int ExecuteBatchedCaseUpdate(
        DataRow[] rows,
        List<(string KeyColumn, string Column, List<(string KeyParameter, string ValueParameter)> Cases)> caseAssignments)
    {
        foreach (var row in rows)
        {
            foreach (var (keyColumn, column, cases) in caseAssignments)
            {
                var dataColumn = _dataTable.Columns[column];
                var keyDataColumn = _dataTable.Columns[keyColumn];
                if (dataColumn is null || keyDataColumn is null)
                {
                    continue;
                }

                foreach (var (keyParameter, valueParameter) in cases)
                {
                    var keyValue = GetParameterValue(keyParameter);
                    if (keyValue is null || keyValue is DBNull)
                    {
                        continue;
                    }

                    var convertedKey = ConvertParamValue(keyValue, keyDataColumn.DataType);
                    if (!Equals(row[keyDataColumn], convertedKey))
                    {
                        continue;
                    }

                    row[dataColumn] = ConvertParamValue(GetParameterValue(valueParameter), dataColumn.DataType);
                    break;
                }
            }
        }

        _dataTable.AcceptChanges();
        return rows.Length;
    }

    /// <summary>
    /// Parses batched CASE assignments of the form
    /// <c>[Col] = CASE WHEN [Key] = @k THEN @v ... ELSE [Col] END</c>.
    /// </summary>
    private List<(string KeyColumn, string Column, List<(string KeyParameter, string ValueParameter)> Cases)> ParseCaseAssignments()
    {
        var results = new List<(string, string, List<(string, string)>)>();
        var setMatch = SetClauseRegex().Match(_commandText);
        if (!setMatch.Success)
        {
            return results;
        }

        var parts = setMatch.Groups[1].Value
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        foreach (var part in parts)
        {
            var equalsIndex = part.IndexOf('=');
            if (equalsIndex < 0)
            {
                continue;
            }

            var column = part[..equalsIndex].Trim().Trim('[', ']');
            var valueExpression = part[(equalsIndex + 1)..].Trim();

            var caseMatches = WhenThenRegex().Matches(valueExpression);
            if (caseMatches.Count == 0)
            {
                continue;
            }

            var cases = new List<(string, string)>();
            string? keyColumn = null;

            foreach (Match caseMatch in caseMatches)
            {
                var keyPart = caseMatch.Groups["key"].Value.Trim();
                var valuePart = caseMatch.Groups["value"].Value.Trim();

                var keyTokens = keyPart.Split('=', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                if (keyTokens.Length != 2)
                {
                    continue;
                }

                keyColumn ??= keyTokens[0].Trim().Trim('[', ']');
                cases.Add((keyTokens[1].Trim(), valuePart));
            }

            if (keyColumn is not null && cases.Count > 0)
            {
                results.Add((keyColumn, column, cases));
            }
        }

        return results;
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
            var trimmed = condition.Trim();

            var inFilter = ConvertInCondition(trimmed);
            if (!string.IsNullOrEmpty(inFilter))
            {
                filters.Add(inFilter);
                continue;
            }

            trimmed = trimmed.Trim('(', ')', ' ');

            var filter = ConvertSingleCondition(trimmed);
            if (!string.IsNullOrEmpty(filter))
            {
                filters.Add(filter);
            }
        }

        return filters.Count > 0 ? string.Join(" AND ", filters) : string.Empty;
    }

    /// <summary>
    /// Converts a batched key filter such as <c>[Id] IN (@p0_Id, @p1_Id)</c> into the
    /// equivalent DataTable filter expression using the resolved parameter values.
    /// </summary>
    private string ConvertInCondition(string condition)
    {
        var match = InConditionRegex().Match(condition);
        if (!match.Success)
        {
            return string.Empty;
        }

        var column = match.Groups[1].Value.Trim().Trim('[', ']');
        var col = _dataTable.Columns[column];
        if (col is null)
        {
            return string.Empty;
        }

        var rawValues = match.Groups[2].Value
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        var values = new List<string>();
        foreach (var raw in rawValues)
        {
            var paramValue = GetParameterValue(raw);
            if (paramValue is null || paramValue is DBNull)
            {
                continue;
            }

            var converted = ConvertParamValue(paramValue, col.DataType);
            values.Add(col.DataType == typeof(string)
                ? $"'{Convert.ToString(converted)?.Replace("'", "''")}'"
                : Convert.ToString(converted) ?? "null");
        }

        if (values.Count == 0)
        {
            return "1=0";
        }

        return $"{column} IN ({string.Join(", ", values)})";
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

    [GeneratedRegex(@"INSERT\s+INTO\s+[^\s]+\s*\((.+?)\)\s*VALUES\s*(?<values>[^;]+?)(?:\s*;.*)?$", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex InsertColumnsValuesRegex();

    [GeneratedRegex(@"SET\s+(.+?)\s+WHERE\s+", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex SetClauseRegex();

    [GeneratedRegex(@"WHEN\s+(?<key>.+?)\s+THEN\s+(?<value>@[^\s]+)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex WhenThenRegex();

    [GeneratedRegex(@"^\[?(?<column>[A-Za-z_][A-Za-z0-9_]*)\]?\s+IN\s*\((?<values>.+)\)$", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex InConditionRegex();

    [GeneratedRegex(@"SELECT\s+(.+?)\s+FROM", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex SelectColumnsRegex();

    [GeneratedRegex(@"CREATE\s+TABLE\s+[^\s(]+\s*\((?<columns>.+)\)\s*;?\s*$", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex CreateTableRegex();
}
