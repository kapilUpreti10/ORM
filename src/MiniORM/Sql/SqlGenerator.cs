using System.Data.Common;
using MiniORM.Exceptions;
using MiniORM.Metadata;
using MiniORM.Providers;
using MiniORM.Query;

namespace MiniORM.Sql;

/// <summary>
/// Default implementation of <see cref="ISqlGenerator"/>.
/// Generates SQL queries and parameters using <see cref="ISqlProvider"/>.
/// </summary>
internal class SqlGenerator : ISqlGenerator
{
    private readonly ISqlProvider _provider;

    /// <summary>
    /// Initializes a new instance of the <see cref="SqlGenerator"/> class.
    /// </summary>
    /// <param name="provider">The database provider.</param>
    public SqlGenerator(ISqlProvider provider)
    {
        _provider = provider ?? throw new ArgumentNullException(nameof(provider));
    }

    /// <inheritdoc />
    public virtual SqlResult GenerateSelect(QueryModel queryModel, EntityMetadata metadata)
    {
        if (queryModel is null) throw new ArgumentNullException(nameof(queryModel));
        if (metadata is null) throw new ArgumentNullException(nameof(metadata));

        var tableName = GetTableName(metadata);
        var columns = (queryModel.SelectedColumns is not null && queryModel.SelectedColumns.Count > 0)
            ? ResolveSelectedColumns(queryModel.SelectedColumns, metadata)
            : metadata.GetColumnNames().ToList();

        var (whereClause, parameters) = BuildWhereClause(queryModel.WhereClauses);
        var orderByClause = BuildOrderByClause(queryModel.OrderByClauses, metadata);

        var sql = _provider.GenerateSelect(
            tableName,
            columns,
            whereClause,
            orderByClause,
            queryModel.SkipCount,
            queryModel.TakeCount);

        return new SqlResult(sql, parameters);
    }

    /// <inheritdoc />
    public virtual SqlResult GenerateCount(QueryModel queryModel, EntityMetadata metadata)
    {
        if (queryModel is null) throw new ArgumentNullException(nameof(queryModel));
        if (metadata is null) throw new ArgumentNullException(nameof(metadata));

        var tableName = GetTableName(metadata);
        var (whereClause, parameters) = BuildWhereClause(queryModel.WhereClauses);

        var sql = _provider.GenerateCount(tableName, whereClause);
        return new SqlResult(sql, parameters);
    }

    /// <inheritdoc />
    public virtual SqlResult GenerateExists(QueryModel queryModel, EntityMetadata metadata)
    {
        if (queryModel is null) throw new ArgumentNullException(nameof(queryModel));
        if (metadata is null) throw new ArgumentNullException(nameof(metadata));

        var tableName = GetTableName(metadata);
        var (whereClause, parameters) = BuildWhereClause(queryModel.WhereClauses);

        var sql = _provider.GenerateExists(tableName, whereClause ?? "1=1");
        return new SqlResult(sql, parameters);
    }

    private static string GetTableName(EntityMetadata metadata)
    {
        return string.IsNullOrWhiteSpace(metadata.Schema)
            ? metadata.TableName
            : $"{metadata.Schema}.{metadata.TableName}";
    }

    private IReadOnlyList<string> ResolveSelectedColumns(IReadOnlyList<string> selectedColumns, EntityMetadata metadata)
    {
        var result = new List<string>(selectedColumns.Count);
        foreach (var col in selectedColumns)
        {
            var prop = metadata.GetPropertyByPropertyName(col) ?? metadata.GetPropertyByColumnName(col);
            if (prop is not null)
            {
                result.Add(prop.ColumnName);
            }
            else
            {
                IdentifierValidator.ValidateSimpleIdentifier(col);
                result.Add(col);
            }
        }
        return result;
    }

    private (string? WhereClause, IReadOnlyList<DbParameter> Parameters) BuildWhereClause(
        IReadOnlyList<(string Condition, object? Parameters)> whereClauses)
    {
        if (whereClauses is null || whereClauses.Count == 0)
        {
            return (null, Array.Empty<DbParameter>());
        }

        var parameters = new List<DbParameter>();
        var conditions = new List<string>(whereClauses.Count);

        foreach (var (condition, paramObj) in whereClauses)
        {
            if (string.IsNullOrWhiteSpace(condition))
            {
                continue;
            }

            conditions.Add(whereClauses.Count > 1 ? $"({condition})" : condition);

            if (paramObj is not null)
            {
                var extractedParams = ParameterBuilder.CreateParameters(_provider, paramObj);
                parameters.AddRange(extractedParams);
            }
        }

        var combinedWhere = conditions.Count > 0 ? string.Join(" AND ", conditions) : null;
        return (combinedWhere, parameters);
    }

    private string? BuildOrderByClause(
        IReadOnlyList<(string Column, bool Descending)> orderByClauses,
        EntityMetadata metadata)
    {
        if (orderByClauses is null || orderByClauses.Count == 0)
        {
            return null;
        }

        var orderParts = new List<string>(orderByClauses.Count);
        foreach (var (column, descending) in orderByClauses)
        {
            var prop = metadata.GetPropertyByPropertyName(column) ?? metadata.GetPropertyByColumnName(column);
            var colName = prop is not null ? prop.ColumnName : column;

            IdentifierValidator.ValidateSimpleIdentifier(colName);
            var quotedCol = _provider.QuoteIdentifier(colName);
            orderParts.Add(descending ? $"{quotedCol} DESC" : $"{quotedCol} ASC");
        }

        return string.Join(", ", orderParts);
    }
}
