using ToSic.Eav.Persistence.Efc.Sys;

using System.Linq.Expressions;
#if !NETFRAMEWORK
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
#endif

namespace ToSic.Eav.Repository.Efc.Sys.DbEntities;

partial class DbEntity
{
    private IQueryable<TsDynDataEntity> GetEntityQuery(bool preferUntracked = false)
    {
        LogDetails.A(nameof(GetEntityQuery));

        return dbStore.SqlDb.TsDynDataEntities.AsNoTrackingOptional(dbStore.Features, preferUntracked)
            .Include(e => e.RelationshipsWithThisAsParent)
            .Include(e => e.RelationshipsWithThisAsChild)
            .Include(e => e.TsDynDataValues)
            .ThenInclude(v => v.TsDynDataValueDimensions)
            .ThenInclude(d => d.Dimension);
    }

    /// <summary>
    /// Get a single Entity by EntityId
    /// </summary>
    /// <returns>Entity or throws InvalidOperationException</returns>
    internal TsDynDataEntity GetDbEntityFull(int entityId, bool preferUntracked = false)
    {
        var l = LogDetails.Fn<TsDynDataEntity>($"Get {entityId}");
        var found = GetEntityQuery().Single(e => e.EntityId == entityId);
        return l.ReturnAsOk(found);
    }

    /// <summary>
    /// Get a single Entity by EntityId
    /// </summary>
    /// <returns>Entity or throws InvalidOperationException</returns>
    internal TsDynDataEntity GetDbEntityStub(int entityId, bool preferUntracked = false)
    {
        var l = LogDetails.Fn<TsDynDataEntity>($"Get {entityId}");
        var found = dbStore.SqlDb.TsDynDataEntities
            .AsNoTrackingOptional(dbStore.Features, preferUntracked)
            .Single(e => e.EntityId == entityId);
        return l.ReturnAsOk(found);
    }

    /// <summary>
    /// Get a single Entity by EntityId
    /// </summary>
    /// <returns>Entity or throws InvalidOperationException</returns>
    internal TsDynDataEntity[] GetDbEntitiesWithChildren(int[] repositoryIds, bool preferUntracked = false)
    {
        var l = LogDetails.Fn<TsDynDataEntity[]>($"Get {repositoryIds.Length}", timer: true);
        // commented because of https://github.com/npgsql/efcore.pg/issues/3461, we can go back with net10.0
        // var found = EntityQuery.Where(e => repositoryIds.Contains(e.EntityId)).ToArray();
        //var found = EntityQuery
        //    .Where(e => Enumerable.Contains(repositoryIds, e.EntityId))
        //    .ToArray();

        // var found = DbContext.SqlDb.ToSicEavEntities.Where(e => repositoryIds.Contains(e.EntityId)).ToArray();
        var found = dbStore.SqlDb.TsDynDataEntities
            .AsNoTrackingOptional(dbStore.Features, preferUntracked)
            .Include(e => e.RelationshipsWithThisAsParent)
            .Where(e => Enumerable.Contains(repositoryIds, e.EntityId))
            .ToArray();
        return l.Return(found, found.Length.ToString());
    }

    public List<TsDynDataEntity> GetDbEntitiesFullUntracked(int[] entityIds)
    {
        // 2025-07-28 2dm removed the Include, as they are currently in the EntityQuery - though not sure if relevant
        var queryBase = GetEntityQuery(preferUntracked: true);

        // commented because of https://github.com/npgsql/efcore.pg/issues/3461, we can go back with net10.0
        // => IncludeMultiple(EntityQuery, includes).Where(e => entityIds.Contains(e.EntityId)).ToList();
        var result = queryBase
            .Where(e => Enumerable.Contains(entityIds, e.EntityId))
            .ToList();
        return result;
    }

    /// <summary>
    /// Get a single Entity by EntityGuid. Ensure it's not deleted and has context's AppId
    /// </summary>
    /// <returns>Entity or throws InvalidOperationException</returns>
    internal TsDynDataEntity GetStandaloneDbEntityStub(Guid entityGuid, bool preferUntracked = false)
        // GetEntity should never return a draft entity that has a published version
    {
        var x = GetEntityStubsByGuid(entityGuid, preferUntracked);
        return x.Single(e => !e.PublishedEntityId.HasValue);
    }


    internal IQueryable<TsDynDataEntity> GetEntityStubsByGuid(Guid entityGuid, bool preferUntracked = false)
        //=> EntityQuery
        => dbStore.SqlDb.TsDynDataEntities
            .AsNoTrackingOptional(dbStore.Features, preferUntracked)
            .Where(e => e.EntityGuid == entityGuid
                                       && e.TransDeletedId == null
                                       && !e.ContentTypeNavigation.TransDeletedId.HasValue
                                       // commented because of https://github.com/npgsql/efcore.pg/issues/3461, we can go back with net10.0
                                       // && DbContext.AppIds.Contains(e.AppId));
                                       && Enumerable.Contains(dbStore.AppIds, e.AppId)
            );

    /// <summary>
    /// Get a single Entity by EntityGuid. Ensure it's not deleted and has context's AppId
    /// </summary>
    /// <returns>Entity or throws InvalidOperationException</returns>
    internal Dictionary<Guid, int> GetMostCurrentDbEntities(Guid[] entityGuids, bool preferUntracked = false)
    {
        // GetEntity should never return a draft entity that has a published version
        var l = LogDetails.Fn<Dictionary<Guid, int>>($"Guids: {entityGuids.Length}; [{string.Join(",", entityGuids)}]; preferUntracked: {preferUntracked}", timer: true);

        var getEntityQuery = GetEntityStubsByGuid(entityGuids, preferUntracked);
        var dbEntityList = getEntityQuery.ToList(); // necessary for EF 3 - before GroupBy so it's then done in memory and not in SQL
        l.A($"SQL found {dbEntityList.Count} entities with IDs: [{string.Join(",", dbEntityList.Select(e => e.EntityId))}]");

        try
        {
            var result = dbEntityList
                .GroupBy(e => e.EntityGuid)
                .ToDictionary(
                    g => g.Key,
                    g => g.Single(e => !e.PublishedEntityId.HasValue).EntityId
                );

            return l.Return(result, result.Count.ToString());
        }
        catch (InvalidOperationException e)
        {
            l.Ex(e);
            throw;
        }

    }

    // 2020-10-07 2dm experiment with fewer requests
    private IQueryable<TsDynDataEntity> GetEntityStubsByGuid(Guid[] entityGuids, bool preferUntracked = false)
        //=> EntityQuery
        => dbStore.SqlDb.TsDynDataEntities
            .AsNoTrackingOptional(dbStore.Features, preferUntracked)
            // TODO: Remove this MySQL workaround once 2sxc requires Oqtane 10.3.0+ in both the
            // project references and the install package. Oqtane supplies the provider at runtime.
            // Oqtane 10.2.x ships MySql.EntityFrameworkCore 10.0.7 or 10.0.9, which can throw
            // NullReferenceException when translating Contains with a Guid[] parameter.
            // Oqtane 10.3.0 ships 10.0.12 (Connector/NET 26.10.0), which fixes MySQL bug #121029.
            // https://bugs.mysql.com/bug.php?id=121029
            //
            // Keep the workaround MySQL-only. On DNN, EF Core 2.1 nests one OR per target GUID.
            // The optimized Razor tutorial import hit SQL Server error 191 with over 1,000 targets.
            // After the upgrade, use the Enumerable.Contains branch for all providers, delete
            // EntityGuidIsOneOf and its using, and retest empty and large GUID sets on MySQL and SQL Server.
            .Where(NeedsMySqlGuidWorkaround()
                ? EntityGuidIsOneOf(entityGuids)
                : e => Enumerable.Contains(entityGuids, e.EntityGuid))
            .Where(e =>
                        e.TransDeletedId == null
                        && e.ContentTypeNavigation.TransDeletedId == null
                        // commented because of https://github.com/npgsql/efcore.pg/issues/3461, we can go back with net10.0
                        // && DbContext.AppIds.Contains(e.AppId)
                        && Enumerable.Contains(dbStore.AppIds, e.AppId)
            );

    private bool NeedsMySqlGuidWorkaround()
    {
#if NETFRAMEWORK
        return false;
#else
        var provider = dbStore.SqlDb.GetService<IDatabaseProvider>();
        // The provider reports its NuGet version with a Connector/NET suffix, e.g. 10.0.9.0+MySQL26.7.0.
        return provider.Name == "MySql.EntityFrameworkCore"
            && Version.TryParse(provider.Version?.Split('+', '-')[0], out var version)
            && version < new Version(10, 0, 12);
#endif
    }

    private static Expression<Func<TsDynDataEntity, bool>> EntityGuidIsOneOf(Guid[] entityGuids)
    {
        var entity = Expression.Parameter(typeof(TsDynDataEntity), "entity");
        var entityGuid = Expression.Property(entity, nameof(TsDynDataEntity.EntityGuid));
        // Use an inline collection so older MySQL providers can translate IN without binding a Guid[] parameter.
        var filter = Expression.Call(typeof(Enumerable), nameof(Enumerable.Contains), [typeof(Guid)],
            Expression.Constant(entityGuids), entityGuid);
        return Expression.Lambda<Func<TsDynDataEntity, bool>>(filter, entity);
    }

    /// <summary>
    /// Test whether Entity exists on current App and is not deleted
    /// </summary>
    internal bool EntityExists(Guid entityGuid, bool preferUntracked = false) => GetEntityStubsByGuid(entityGuid, preferUntracked).Any();

}
