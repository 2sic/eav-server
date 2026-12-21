using System.Collections.Immutable;
using ToSic.Eav.Data.Sys.Entities;
using ToSic.Eav.DataSources;
using ToSic.Eav.Services;

namespace ToSic.Eav.Apps.Sys.Work;

/// <summary>
/// WIP - meant as a replacement of EntityRuntime with clean architecture
/// </summary>
[ShowApiWhenReleased(ShowApiMode.Never)]
public class WorkEntities(LazySvc<IDataSourcesService> dataSourceFactory)
    : ServiceWithSetup<IAppDataContext>("ApS.EnRead", connect: [dataSourceFactory])
{
    /// <summary>
    /// All entities in the app - this also includes system entities like data-source configuration etc.
    /// </summary>
    /// <remarks>
    /// This is NOT draft-aware.
    /// </remarks>
    public IImmutableList<IEntity> All()
        => MyOptions.AppReader.List;

    /// <summary>
    /// Get this item or return null if not found
    /// </summary>
    public IEntity? Get(int entityId)
        => MyOptions.AppReader.List.TryGetByRepoId(entityId);

    /// <summary>
    /// Get this item or return null if not found
    /// </summary>
    /// <returns></returns>
    public IEntity? Get(Guid entityGuid)
        => MyOptions.AppReader.List.TryGetOne(entityGuid);

    /// <summary>
    /// Get all items of a specific content-type - this is draft aware.
    /// </summary>
    /// <param name="contentTypeName"></param>
    /// <returns></returns>
    public IEnumerable<IEntity> Get(string contentTypeName)
    {
        // Create type filter; might optimize to use cache for including published & unpublished
        var typeFilter = dataSourceFactory.Value
            .Create<EntityTypeFilter>(DataSourceOptions.OfDataSource(MyOptions.Data));
        typeFilter.TypeName = contentTypeName;

        return typeFilter.List;
    }
}
