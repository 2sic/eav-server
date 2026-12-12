using ToSic.Eav.Data.Sys.Entities;

namespace ToSic.Eav.Data;

/// <summary>
/// Helper extensions for lists of entities.
/// </summary>
/// <remarks>
/// Has been used internally since forever, made public in v21.
/// </remarks>
[PublicApi]
public static partial class EntityListExtensions
{
#if DEBUG
    // ReSharper disable NotAccessedField.Local
    private static int _countOneId;
    private static int _countOneGuid;
    private static int _countOneHas;
    //// ReSharper restore NotAccessedField.Local
#endif

    /// <summary>
    /// Get an entity with an entity-id - or exception if not found
    /// </summary>
    /// <remarks>
    /// Changed in v23, kind of **breaking** but rarely used.
    /// Previously return `null` if not found, now throws an exception.
    /// Use `TryGetOne` if you want the old behavior.
    /// </remarks>
    /// <param name="list"></param>
    /// <param name="id"></param>
    /// <returns></returns>
    /// <exception cref="ArgumentOutOfRangeException"></exception>
    public static IEntity GetOne(this IEnumerable<IEntity> list, int id)
        => list.TryGetOne(id) ?? throw new ArgumentOutOfRangeException(nameof(id), $"Entity with ID {id} not found.");

    /// <summary>
    /// Get an entity with an entity-id - or null if not found
    /// </summary>
    /// Added in v23 for consistent naming.
    /// <param name="list"></param>
    /// <param name="id"></param>
    /// <returns></returns>
    public static IEntity? TryGetOne(this IEnumerable<IEntity> list, int id)
    {
#if DEBUG
        _countOneId++;
#endif
        return SysPerfSettings.CacheListAutoIndex && list is ImmutableSmartList fastList
            ? fastList.Fast.TryGet(id)
            : list.FirstOrDefault(e => e.EntityId == id);
    }

    /// <summary>
    /// get an entity based on the guid - or exception if not found
    /// </summary>
    /// <remarks>
    /// Changed in v23, kind of **breaking** but rarely used.
    /// Previously return `null` if not found, now throws an exception.
    /// Use `TryGetOne` if you want the old behavior.
    /// </remarks>
    /// <param name="list"></param>
    /// <param name="guid"></param>
    /// <returns></returns>
    /// <exception cref="ArgumentOutOfRangeException"></exception>
    public static IEntity GetOne(this IEnumerable<IEntity> list, Guid guid)
        => list.TryGetOne(guid) ?? throw new ArgumentOutOfRangeException(nameof(guid), $"Entity with GUID {guid} not found.");

    /// <summary>
    /// get an entity based on the guid - or null if not found
    /// </summary>
    /// Added in v23 for consistent naming.
    /// <param name="list"></param>
    /// <param name="guid"></param>
    /// <returns></returns>
    public static IEntity? TryGetOne(this IEnumerable<IEntity> list, Guid guid)
    {
#if DEBUG
        _countOneGuid++;
#endif
        return SysPerfSettings.CacheListAutoIndex && list is ImmutableSmartList fastList
            ? fastList.Fast.TryGet(guid)
            : list.FirstOrDefault(e => e.EntityGuid == guid);
    }


    /// <summary>
    /// Check if an entity is available. 
    /// Mainly used in special cases where published/unpublished are hidden/visible
    /// </summary>
    /// <param name="list"></param>
    /// <param name="id"></param>
    /// <returns></returns>
    public static bool Contains(this IEnumerable<IEntity> list, int id)
    {
#if DEBUG
        _countOneHas++;
#endif
        return SysPerfSettings.CacheListAutoIndex && list is ImmutableSmartList fastList
            ? fastList.Fast.Contains(id)
            : list.Any(e => e.EntityId == id || e.RepositoryId == id);
    }
}
