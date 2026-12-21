using System.Collections.Concurrent;
using System.Collections.Immutable;

namespace ToSic.Eav.Data.Sys.Entities;

[ShowApiWhenReleased(ShowApiMode.Never)]
internal class LazyFastAccess(IImmutableList<IEntity> list)
{
    public IEntity? TryGet(int id)
    {
#if DEBUG
        IEntityExtensions.CountOneIdOpt++;
#endif
        // Check if ID was already cached
        if (_byInt.TryGetValue(id, out var result))
            return result;

        // If not, search in the list and cache the result
        result = _list.FirstOrDefault(e => e.EntityId == id);
        _byInt.TryAdd(id, result);
        return result;
    }
    public IEntity? TryGetByRepoId(int id)
    {
#if DEBUG
        IEntityExtensions.CountOneRepoOpt++;
#endif
        // Check if RepositoryId was already cached
        if (_byRepoId.TryGetValue(id, out var result))
            return result;
        // If not, search in the list and cache the result
        result = _list.FirstOrDefault(e => e.RepositoryId == id);
        _byRepoId.TryAdd(id, result);
        return result;
    }

    public bool Contains(int id)
    {
#if DEBUG
        IEntityExtensions.CountOneHasOpt++;
#endif
        if (_has.TryGetValue(id, out var result))
            return result;
        var found = TryGet(id) ?? TryGetByRepoId(id);
        var status = found != null;
        _has.TryAdd(id, status);
        return status;
    }

    public IEntity? TryGet(Guid id)
    {
#if DEBUG
        IEntityExtensions.CountOneGuidOpt++;
#endif
        if (_byGuid.TryGetValue(id, out var result))
            return result;
        result = _list.FirstOrDefault(e => e.EntityGuid == id);
        _byGuid.TryAdd(id, result);
        return result;
    }

    public IImmutableList<IEntity> OfType(string name)
    {
#if DEBUG
        IEntityExtensions.CountOneOfContentTypeOpt++;
#endif
        if (_ofTypeImmutable.TryGetValue(name, out var found))
            return found;

        var newEntry = _list
            .Where(e => e.Type.Is(name))
            .ToImmutableOpt();
        _ofTypeImmutable.TryAdd(name, newEntry);
        return newEntry;
    }

    public ICollection<IEntity> OfTypeCol(string name)
    {
#if DEBUG
        IEntityExtensions.CountOneOfContentTypeOpt++;
#endif
        if (_ofTypeCollection.TryGetValue(name, out var found))
            return found;

        var newEntry = _list
            .Where(e => e.Type.Is(name))
            .ToListOpt();
        _ofTypeCollection.TryAdd(name, newEntry);
        return newEntry;
    }

    private readonly IEnumerable<IEntity> _list = list;

    private readonly ConcurrentDictionary<int, IEntity?> _byInt = new();
    private readonly ConcurrentDictionary<int, IEntity?> _byRepoId = new();
    private readonly ConcurrentDictionary<Guid, IEntity?> _byGuid = new();
    private readonly ConcurrentDictionary<int, bool> _has = new();

    private readonly ConcurrentDictionary<string, IImmutableList<IEntity>> _ofTypeImmutable =
        new(StringComparer.InvariantCultureIgnoreCase);

    private readonly ConcurrentDictionary<string, ICollection<IEntity>> _ofTypeCollection =
        new(StringComparer.InvariantCultureIgnoreCase);

}