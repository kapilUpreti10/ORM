using System.Data.Common;
using System.Linq.Expressions;
using System.Reflection;
using MiniORM.Exceptions;
using MiniORM.Metadata;
using MiniORM.Providers;
using MiniORM.Query;
using MiniORM.Sql;

namespace MiniORM.Relationships;

/// <summary>
/// Builds and executes explicit relationship queries.
/// MiniORM deliberately has no navigation properties and no lazy-loading proxies: a relationship
/// is loaded only when the caller asks for it, producing a single predictable SELECT.
/// This type contains no I/O of its own — it reuses the existing query pipeline.
/// </summary>
internal static class RelationshipLoader
{
    /// <summary>
    /// Resolves the foreign key on the related entity that points back at the parent entity.
    /// </summary>
    /// <param name="relatedMetadata">Metadata of the related (dependent) entity.</param>
    /// <param name="parentType">The parent (principal) entity type.</param>
    /// <returns>The resolved foreign key metadata.</returns>
    /// <exception cref="MappingException">Thrown when the related entity declares no matching foreign key.</exception>
    public static ForeignKeyMetadata ResolveForeignKey(EntityMetadata relatedMetadata, Type parentType)
    {
        var foreignKey = relatedMetadata.GetForeignKeyTo(parentType)
                         ?? relatedMetadata.GetForeignKeyByReferencedName(parentType.Name);

        if (foreignKey is null)
        {
            var available = relatedMetadata.ForeignKeys.Count == 0
                ? "none"
                : string.Join(", ", relatedMetadata.ForeignKeys.Select(fk => fk.ForeignKeyProperty.PropertyName));

            throw new MappingException(
                $"Entity '{relatedMetadata.EntityType.Name}' has no foreign key referencing '{parentType.Name}'. " +
                $"Available foreign keys: {available}.",
                relatedMetadata.EntityType);
        }

        return foreignKey;
    }

    /// <summary>
    /// Resolves the column a relationship is filtered on from an explicit foreign key selector.
    /// </summary>
    /// <typeparam name="TRelated">The related (dependent) entity type.</typeparam>
    /// <param name="expression">Expression selecting the foreign key property, e.g. <c>o =&gt; o.UserId</c>.</param>
    /// <param name="relatedMetadata">Metadata of the related entity.</param>
    /// <returns>The foreign key column name.</returns>
    /// <exception cref="MappingException">Thrown when the selected property is not a mapped foreign key.</exception>
    public static string ResolveForeignKeyColumn<TRelated>(
        Expression<Func<TRelated, object?>> expression,
        EntityMetadata relatedMetadata)
    {
        var property = GetSelectedProperty(expression, typeof(TRelated), "foreignKeySelector");
        var propertyMetadata = relatedMetadata.GetPropertyByPropertyName(property.Name);

        if (propertyMetadata is null)
        {
            throw new MappingException(
                $"Property '{property.Name}' is not mapped on entity '{typeof(TRelated).Name}'.",
                typeof(TRelated),
                property.Name);
        }

        if (!propertyMetadata.IsForeignKey)
        {
            throw new MappingException(
                $"Property '{property.Name}' on entity '{typeof(TRelated).Name}' is not a foreign key. " +
                "Name it '{Entity}Id' or annotate it with [ForeignKey] before using it in a relationship query.",
                typeof(TRelated),
                property.Name);
        }

        return propertyMetadata.ColumnName;
    }

    /// <summary>
    /// Reads the value a relationship is keyed on from a parent entity instance.
    /// </summary>
    /// <typeparam name="TParent">The parent (principal) entity type.</typeparam>
    /// <param name="expression">Expression selecting the parent's key property, e.g. <c>u =&gt; u.Id</c>.</param>
    /// <param name="parent">The parent entity instance.</param>
    /// <returns>The parent key value.</returns>
    public static object? GetParentKeyValue<TParent>(
        Expression<Func<TParent, object?>> expression,
        TParent parent)
    {
        var property = GetSelectedProperty(expression, typeof(TParent), "parentKeySelector");
        return property.GetValue(parent);
    }

    /// <summary>
    /// Builds the WHERE clause and parameter matching related entities to a parent key value.
    /// </summary>
    /// <param name="provider">The SQL provider dialect.</param>
    /// <param name="relatedMetadata">Metadata of the related entity.</param>
    /// <param name="foreignKeyColumn">The related entity's foreign key column name.</param>
    /// <param name="foreignKeyValue">The parent key value to match against.</param>
    /// <returns>The WHERE clause and the parameters to bind to it.</returns>
    public static (string WhereClause, DbParameter[] Parameters) BuildForeignKeyFilter(
        ISqlProvider provider,
        EntityMetadata relatedMetadata,
        string foreignKeyColumn,
        object? foreignKeyValue)
    {
        IdentifierValidator.ValidateSimpleIdentifier(foreignKeyColumn);

        var parameterName = ParameterBuilder.FormatParameterName(
            provider,
            $"related_{relatedMetadata.EntityType.Name}_{foreignKeyColumn}");

        var whereClause = $"{provider.QuoteIdentifier(foreignKeyColumn)} = {parameterName}";
        var parameters = new[] { provider.CreateParameter(parameterName, foreignKeyValue ?? DBNull.Value) };

        return (whereClause, parameters);
    }

    /// <summary>
    /// Executes a relationship query for a single parent key value.
    /// </summary>
    /// <typeparam name="TRelated">The related (dependent) entity type.</typeparam>
    /// <param name="provider">The SQL provider dialect.</param>
    /// <param name="query">The base query to constrain and execute.</param>
    /// <param name="relatedMetadata">Metadata of the related entity.</param>
    /// <param name="foreignKeyColumn">The related entity's foreign key column name.</param>
    /// <param name="foreignKeyValue">The parent key value to match against.</param>
    /// <returns>The matching related entities.</returns>
    public static IReadOnlyList<TRelated> Execute<TRelated>(
        ISqlProvider provider,
        IQuery<TRelated> query,
        EntityMetadata relatedMetadata,
        string foreignKeyColumn,
        object? foreignKeyValue)
        where TRelated : class
    {
        var (whereClause, parameters) = BuildForeignKeyFilter(
            provider, relatedMetadata, foreignKeyColumn, foreignKeyValue);

        return query.Where(whereClause, parameters).List();
    }

    /// <summary>
    /// Executes a relationship query for a single parent key value (async).
    /// </summary>
    /// <typeparam name="TRelated">The related (dependent) entity type.</typeparam>
    /// <param name="provider">The SQL provider dialect.</param>
    /// <param name="query">The base query to constrain and execute.</param>
    /// <param name="relatedMetadata">Metadata of the related entity.</param>
    /// <param name="foreignKeyColumn">The related entity's foreign key column name.</param>
    /// <param name="foreignKeyValue">The parent key value to match against.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The matching related entities.</returns>
    public static Task<IReadOnlyList<TRelated>> ExecuteAsync<TRelated>(
        ISqlProvider provider,
        IQuery<TRelated> query,
        EntityMetadata relatedMetadata,
        string foreignKeyColumn,
        object? foreignKeyValue,
        CancellationToken cancellationToken = default)
        where TRelated : class
    {
        var (whereClause, parameters) = BuildForeignKeyFilter(
            provider, relatedMetadata, foreignKeyColumn, foreignKeyValue);

        return query.Where(whereClause, parameters).ListAsync(cancellationToken);
    }

    /// <summary>
    /// Extracts the property targeted by a simple property-access expression.
    /// </summary>
    /// <typeparam name="T">The entity type the expression is bound to.</typeparam>
    /// <param name="expression">The expression to inspect.</param>
    /// <param name="entityType">The entity type, used in error messages.</param>
    /// <param name="parameterName">The calling method's parameter name, used in error messages.</param>
    /// <returns>The targeted property.</returns>
    /// <exception cref="ArgumentException">Thrown when the expression is not a direct property access.</exception>
    public static PropertyInfo GetSelectedProperty<T>(
        Expression<Func<T, object?>> expression,
        Type entityType,
        string parameterName)
    {
        if (expression is null)
        {
            throw new ArgumentNullException(parameterName);
        }

        // Lambdas returning object? are boxed, which wraps the property access in a Convert node.
        var body = expression.Body;
        while (body is UnaryExpression { NodeType: ExpressionType.Convert or ExpressionType.ConvertChecked } conversion)
        {
            body = conversion.Operand;
        }

        if (body is not MemberExpression member ||
            member.Member is not PropertyInfo property ||
            member.Expression is not ParameterExpression)
        {
            throw new ArgumentException(
                $"Expression must be a direct property access such as 'x => x.PropertyName' on entity '{entityType.Name}'.",
                parameterName);
        }

        return property;
    }
}
