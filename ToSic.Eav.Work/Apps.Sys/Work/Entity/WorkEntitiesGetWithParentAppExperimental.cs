using ToSic.Eav.DataSources;
using ToSic.Eav.Services;

namespace ToSic.Eav.Apps.Sys.Work;

/// <summary>
/// WIP
/// </summary>
[ShowApiWhenReleased(ShowApiMode.Never)]
public class WorkEntitiesGetWithParentAppExperimental(LazySvc<IDataSourcesService> dataSourceFactory)
    : ServiceWithSetup<IAppDataContext>("ApS.EnRead", connect: [dataSourceFactory])
{

    public IEnumerable<IEntity> Get(string contentTypeName)
    {
        var l = Log.Fn<IEnumerable<IEntity>>($"{nameof(contentTypeName)}: {contentTypeName}");
        var appWithParents = dataSourceFactory.Value
            .Create<AppWithParents>(DataSourceOptions.OfDataSource(MyOptions.Data));

        // Create type filter; might optimize to use cache for including published & unpublished
        var typeFilter = dataSourceFactory.Value
            .Create<EntityTypeFilter>(DataSourceOptions.OfDataSource(appWithParents));
        typeFilter.TypeName = contentTypeName;

        return l.Return(typeFilter.List);
    }
}
