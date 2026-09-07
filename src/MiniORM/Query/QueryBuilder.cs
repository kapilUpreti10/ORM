namespace MiniORM.Query;

/// <summary>
/// Implementation of <see cref="IQueryBuilder"/> that builds and validates query models.
/// </summary>
internal sealed class QueryBuilder : IQueryBuilder
{
    public QueryModel CreateInitialModel(Type entityType)
    {
        return new QueryModel(entityType);
    }

    public QueryModel AddWhere(QueryModel model, string condition, object? parameters)
    {
        if (model is null)
        {
            throw new ArgumentNullException(nameof(model));
        }

        return model.WithWhere(condition, parameters);
    }

    public QueryModel AddOrderBy(QueryModel model, string columnExpression)
    {
        if (model is null)
        {
            throw new ArgumentNullException(nameof(model));
        }

        if (string.IsNullOrWhiteSpace(columnExpression))
        {
            throw new ArgumentException("ORDER BY expression cannot be null or empty.", nameof(columnExpression));
        }

        var parts = columnExpression.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var currentModel = model;

        foreach (var part in parts)
        {
            var tokens = part.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            if (tokens.Length == 1)
            {
                currentModel = currentModel.WithOrderBy(tokens[0], descending: false);
            }
            else if (tokens.Length == 2)
            {
                var direction = tokens[1].ToUpperInvariant();
                if (direction == "DESC")
                {
                    currentModel = currentModel.WithOrderBy(tokens[0], descending: true);
                }
                else if (direction == "ASC")
                {
                    currentModel = currentModel.WithOrderBy(tokens[0], descending: false);
                }
                else
                {
                    throw new ArgumentException($"Invalid ORDER BY direction '{tokens[1]}'. Expected 'ASC' or 'DESC'.", nameof(columnExpression));
                }
            }
            else
            {
                throw new ArgumentException($"Invalid ORDER BY expression '{part}'.", nameof(columnExpression));
            }
        }

        return currentModel;
    }

    public QueryModel SetSkip(QueryModel model, int count)
    {
        if (model is null)
        {
            throw new ArgumentNullException(nameof(model));
        }

        return model.WithSkip(count);
    }

    public QueryModel SetTake(QueryModel model, int count)
    {
        if (model is null)
        {
            throw new ArgumentNullException(nameof(model));
        }

        return model.WithTake(count);
    }

    public QueryModel SetSelect(QueryModel model, params string[] columns)
    {
        if (model is null)
        {
            throw new ArgumentNullException(nameof(model));
        }

        return model.WithSelect(columns);
    }
}
