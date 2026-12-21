using ToSic.Eav.Apps.AppReader.Sys;
using ToSic.Eav.Apps.Sys.State.AppStateBuilder;
using ToSic.Eav.Data.Sys.Entities;
using ToSic.Sys.Utils;
using ToSic.Eav.Repository.Efc.Sys.DbParts;
using ToSic.Eav.Repository.Efc.Sys.DbStorage;

namespace ToSic.Eav.Apps.Sys.Work;

[ShowApiWhenReleased(ShowApiMode.Never)]
public class WorkEntityDelete(Generator<IAppStateBuilder> stateBuilder)
    : ServiceWithSetup<IAppWorkContext>("Wrk.EntDel", connect: [stateBuilder])
{
    //public bool Delete(Guid guid, bool force = false)
    //{
    //    var l = Log.Fn<bool>($"delete guid:{guid}");
    //    // todo: check if GetMostCurrentDbEntity... can't be in the app-layer
    //    var idToDelete = MyOptions.DbStorage.Entities.GetStandaloneDbEntityStub(guid, preferUntracked: true).EntityId;
    //    return l.Return(Delete([idToDelete], force: force));
    //}
    
    public bool Delete(IEnumerable<Guid> guids, string? contentType = null,bool force = false, int? parentId = null, string? parentField = null)
    {
        var l = Log.Fn<bool>($"delete guid:{guids}");
        // todo: check if GetMostCurrentDbEntity... can't be in the app-layer
        var idToDelete = guids
            .Select(guid => MyOptions.DbStorage.Entities.GetStandaloneDbEntityStub(guid, preferUntracked: true).EntityId)
            .ToArray();
        return l.Return(Delete(idToDelete, contentType: contentType, force: force, parentId: parentId, parentField: parentField));
    }


    public bool Delete(int id, string? contentType = null, bool force = false, bool skipIfCant = false,
        int? parentId = null, string? parentField = null)
        => Delete([id], contentType, force, skipIfCant, parentId, parentField);

    public bool Delete(ICollection<int> ids)
        => Log.Quick(parameters: $"ids:{ids.Count}", timer: true, func:
            () => Delete([.. ids], null, false, true));


    /// <summary>
    /// delete an entity
    /// </summary>
    /// <param name="ids"></param>
    /// <param name="contentType">optional content-type name to check before deleting</param>
    /// <param name="force">force delete even if there are relationships, resulting in removal of the relationships</param>
    /// <param name="skipIfCant">skip deleting if relationships exist and force is false</param>
    /// <param name="parentId"></param>
    /// <param name="parentField"></param>
    /// <returns></returns>
    /// <exception cref="Exception"></exception>
    public bool Delete(int[] ids, string? contentType = null, bool force = false, bool skipIfCant = false, int? parentId = null, string? parentField = null) 
    {
        var l = Log.Fn<bool>($"delete id:{ids.Length}, type:{contentType}, force:{force}", timer: true);
        // do optional type-check and if necessary, throw error
        BatchCheckTypesMatch(ids, contentType);

        // get related metadata ids
        var metaDataIds = new List<int>();
        foreach (var id in ids)
            CollectMetaDataIdsRecursively(id, ref metaDataIds);

        var deleteIds = ids.ToList();
        if (metaDataIds.Count != 0)
            deleteIds.AddRange(metaDataIds);

        // check if we can delete entities with metadata, or throw exception
        var oks = CheckForDeletePreWarningsBatch([.. deleteIds], force, skipIfCant, parentId, parentField);

        // Before deleting, persist a history snapshot which also captures inbound parent relations.
        // This is important because delete will remove inbound parent relationships.
        var db = MyOptions.DbStorage;
        SaveEntityHistoryWithInboundParents(db, [.. deleteIds]);

        // then delete entities with metadata without app cache purge
        var repositoryIds = deleteIds.ToArray();
        var ok = false;
        db.DoButSkipAppCachePurge(() => ok = db.Entities.DeleteEntities(repositoryIds, true, true));

        // remove entity from cache
        // introduced in v15.05 to reduce work on entity delete
        // in past we PurgeApp in whole on each entity delete
        // this should be much faster, but side effects are possible.
        var builder = stateBuilder.New().Init(MyOptions.AppReader.GetCache());
        builder.RemoveEntities(repositoryIds, true);

        return l.Return(ok);
    }

    private void SaveEntityHistoryWithInboundParents(DbStorage db, IReadOnlyCollection<int> entityIds)
    {
        var l = Log.Fn(timer: true);
        if (entityIds.Count == 0)
            return;

        // Reuse centralized versioning helper which enriches history JSON with inbound parents.
        // Must happen BEFORE delete, as delete will remove inbound parent relationships.
        var parentRef = DbVersioning.ParentRefForApp(MyOptions.AppId);

        var items = entityIds
            .Select(id => (Id: id, Entity: MyOptions.AppReader.List.TryGetByRepoId(id)))
            .Where(x => x.Entity != null)
            .Select(x => (
                Entity: x.Entity!,
                EntityId: x.Id,
                EntityGuid: x.Entity!.EntityGuid,
                ParentRef: parentRef
            ))
            .ToList();

        if (items.Count == 0)
            return;

        var historyEntries = db.Versioning.PrepareHistoryEntriesWithInboundParents(items);
        if (historyEntries.Count == 0)
            return;

        db.Versioning.Save(historyEntries);
        l.Done();
    }


    private void CollectMetaDataIdsRecursively(int id, ref List<int> metaDataIds)
    {
        var childrenMetaDataIds = MyOptions.AppReader.List.TryGetByRepoId(id)!
            .Metadata
            .Select(md => md.EntityId)
            .ToList();
        if (!childrenMetaDataIds.Any())
            return;
        foreach (var childrenMetadataId in childrenMetaDataIds)
            CollectMetaDataIdsRecursively(childrenMetadataId, ref metaDataIds);
        metaDataIds.AddRange(childrenMetaDataIds);
    }

    private Dictionary<int, (bool, string)> CheckForDeletePreWarningsBatch(int[] ids, bool force, bool skipIfCant, int? parentId = null, string? parentField = null)
    {
        var canDeleteList = CheckForDeletePreWarnings(ids, parentId, parentField);

        // Construct error messages for those which can't be deleted
        var relevantErrors = canDeleteList
            .Where(cd => cd.Value.HasMessages && !force && !skipIfCant)
            .Select(cd => $"Can't delete Item {cd.Key}. It is used by others. {cd.Value.Messages}")
            .ToList();
        
        // Log each one
        foreach (var msg in relevantErrors)
            Log.A(msg);

        // If any errors, throw exception
        var consolidated = string.Join(", ", relevantErrors);
        return consolidated.HasValue()
            ? throw new InvalidOperationException(consolidated)
            : canDeleteList;
    }

    private void BatchCheckTypesMatch(int[] ids, string? contentType)
    {
        foreach (var id in ids)
        {
            var found = MyOptions.AppReader.List.TryGetByRepoId(id)!;
            if (contentType != null && found.Type.Name != contentType && found.Type.NameId != contentType)
                throw new KeyNotFoundException($"Can't find {id}of type '{contentType}', will not delete.");
        }
    }

    /// <summary>
    /// Find out if deleting is possible - based on use of the entity by other relationships and metadata.
    /// </summary>
    /// <param name="entityId"></param>
    /// <param name="parentId"></param>
    /// <param name="parentField"></param>
    /// <returns></returns>
    internal (bool HasMessages, string Messages) CheckForDeletePreWarnings(int entityId, int? parentId = null, string? parentField = null)
        => CheckForDeletePreWarnings([entityId], parentId, parentField).First().Value;

    /// <summary>
    /// Find out if deleting is possible - based on use of the entity by other relationships and metadata.
    /// </summary>
    /// <param name="ids"></param>
    /// <param name="parentId"></param>
    /// <param name="parentField"></param>
    /// <returns></returns>
    private Dictionary<int, (bool HasMessages, string Messages)> CheckForDeletePreWarnings(int[] ids, int? parentId = null, string? parentField = null)
    {
        var canDeleteList = new Dictionary<int, (bool HasMessages, string Messages)>();

        var relationships = MyOptions.AppReader.GetRelationships();

        foreach (var entityId in ids)
        {
            var messages = new List<string>();

            var parents = relationships.List
                .Where(r => r.Child.EntityId == entityId)
                .ToList();

            // when have it, ignore first relation with part
            if (parentId.HasValue && !string.IsNullOrEmpty(parentField))
            {
                var parentToIgnore = parents
                    .FirstOrDefault(r => r.Parent.EntityId == parentId && r.Parent.Attributes.ContainsKey(parentField!));
                if (parentToIgnore != null)
                    parents.Remove(parentToIgnore);
            }

            var parentsInfoForMessages = parents
                .Select(r => TryToGetMoreInfosAboutDependency(r.Parent))
                .ToList();

            if (parentsInfoForMessages.Any())
                messages.Add(
                    $"Found {parentsInfoForMessages.Count} relationships where this is a child - the parents are: {string.Join(", ", parentsInfoForMessages)}.");

            /* Next part related to detection of children and metadata is commented because
            when an item has children or metadata, it can be deleted without force. 
            Force should only be required, if other items point to this. */

            //var children = relationships.List.Where(r => r.Parent.EntityId == entityId)
            //    .Select(r => TryToGetMoreInfosAboutDependency(r.Child)).ToList();

            //if (children.Any())
            //    messages.Add(
            //        $"Found {children.Count} entities which are assigned children: {string.Join(", ", children)}.");

            //var entity = Parent.Read.Entities.Get(entityId);

            //// check if entity has metadata
            //if (entity.Metadata.Any())
            //    messages.Add($"Found {entity.Metadata.Count()} metadata which are assigned.");

            //// check if entity is metadata
            //if (entity.MetadataFor?.IsMetadata ?? false)
            //    messages.Add($"Entity is metadata of other entity.");

            canDeleteList.Add(entityId, (messages.Any(), string.Join(" ", messages)));
        }

        return canDeleteList.Count != ids.Length
            ? throw new("Delete check failed, results doesn't match request")
            : canDeleteList;
    }

    private static string TryToGetMoreInfosAboutDependency(IEntity dependency)
    {
        try
        {
            return dependency.Type.Name;
        }
        catch
        {
            return "Relationships but was not able to look up more details to show a nicer error.";
        }
    }

}