using ToSic.Eav.DataSource.OData;
using ToSic.Eav.DataSources;
using ToSic.Eav.Services;
using ToSic.Sys.OData;

namespace ToSic.Eav.Apps.Sys.Work;

/// <summary>
/// WIP
/// </summary>
[ShowApiWhenReleased(ShowApiMode.Never)]
public class WorkEntitiesWithUrlFilter(LazySvc<IDataSourcesService> dataSourceFactory)
    : ServiceWithSetup<IAppDataContext>("ApS.EnRead", connect: [dataSourceFactory])
{

    public IEnumerable<IEntity> Get(string contentTypeName, Uri? fullRequest)
    {
        // Create type filter
        // need to go to cache, to include published & unpublished
        var typeFilter = dataSourceFactory.Value
            .Create<EntityTypeFilter>(DataSourceOptions.OfDataSource(MyOptions.Data));
        typeFilter.TypeName = contentTypeName;

        if (fullRequest is null)
            return typeFilter.List;

        var systemQueryOptions = SystemQueryOptionsParser.Parse(fullRequest);
        if (!systemQueryOptions.AllRaw.Any())
            return typeFilter.List;

        // v20 support OData filtering, sorting... if present in query string
        var query = systemQueryOptions.ToQuery();
        var engine = new ODataQueryEngine(dataSourceFactory.Value);
        var result = engine.Execute(typeFilter, query);
        return result.Items;
    }
}
