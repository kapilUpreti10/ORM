using System.Data.Common;
using MiniORM.Metadata;

namespace MiniORM.Materialization;

/// <summary>
/// Reflection-based materializer for hydrating entities from ADO.NET DataReaders.
/// </summary>
/// <typeparam name="T">The entity type.</typeparam>
internal class Materializer<T> : IMaterializer<T> where T : class
{
    /// <inheritdoc />
    public virtual T MaterializeRow(DbDataReader reader, EntityMetadata metadata)
    {
        if (reader is null) throw new ArgumentNullException(nameof(reader));
        if (metadata is null) throw new ArgumentNullException(nameof(metadata));

        var ordinalMap = new ColumnOrdinalMap(reader);
        return MaterializeRowInternal(reader, metadata, ordinalMap);
    }

    /// <inheritdoc />
    public virtual IReadOnlyList<T> MaterializeAll(DbDataReader reader, EntityMetadata metadata)
    {
        if (reader is null) throw new ArgumentNullException(nameof(reader));
        if (metadata is null) throw new ArgumentNullException(nameof(metadata));

        var ordinalMap = new ColumnOrdinalMap(reader);
        var results = new List<T>();
        while (reader.Read())
        {
            results.Add(MaterializeRowInternal(reader, metadata, ordinalMap));
        }
        return results;
    }

    /// <inheritdoc />
    public virtual async Task<IReadOnlyList<T>> MaterializeAllAsync(DbDataReader reader, EntityMetadata metadata, CancellationToken cancellationToken = default)
    {
        if (reader is null) throw new ArgumentNullException(nameof(reader));
        if (metadata is null) throw new ArgumentNullException(nameof(metadata));

        var ordinalMap = new ColumnOrdinalMap(reader);
        var results = new List<T>();
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            results.Add(MaterializeRowInternal(reader, metadata, ordinalMap));
        }
        return results;
    }

    private static T MaterializeRowInternal(DbDataReader reader, EntityMetadata metadata, ColumnOrdinalMap ordinalMap)
    {
        var instance = (T)Activator.CreateInstance(typeof(T))!;

        foreach (var property in metadata.Properties)
        {
            if (ordinalMap.TryGetOrdinal(property.ColumnName, out int ordinal) ||
                ordinalMap.TryGetOrdinal(property.PropertyName, out ordinal))
            {
                var rawValue = reader.GetValue(ordinal);
                var convertedValue = ValueConverter.ConvertValue(rawValue, property.PropertyType);
                property.SetValue(instance, convertedValue);
            }
        }

        return instance;
    }
}
