using ToSic.Eav.Apps;
using ToSic.Eav.DataSource.Sys;

namespace ToSic.Eav.DataSources;

/// <inheritdoc />
/// <summary>
/// Keep only entities of a specific content-type
/// </summary>
[PublicApi]
[VisualQuery(
    NiceName = "Type-Filter",
    UiHint = "Only keep items of the specified type",
    Icon = DataSourceIcons.RouteAlt,
    Type = DataSourceType.Filter, 
    NameId = "d045a273-045f-427a-96f8-eeae6c6145ee",
    NameIds = ["ToSic.Eav.DataSources.EntityTypeFilter, ToSic.Eav.DataSources"],
    In = [DataSourceConstants.InStreamDefaultRequired],
    ConfigurationType = "|Config ToSic.Eav.DataSources.EntityTypeFilter",
    HelpLink = "https://go.2sxc.org/DsTypeFilter")]
[method: PrivateApi]
public class EntityTypeFilter(IAppReaderFactory appReaders, DataSourceBase.Dependencies services)
    : DataSourceBase(services, callSetup: true, $"{DataSourceConstantsInternal.LogPrefix}.TypeF")
{
    #region Configuration-properties: TypeName

    /// <summary>
    /// The name of the type to filter for. Either the normal name or the 'StaticName' which is usually a GUID.
    /// </summary>
    [Configuration]
    public string TypeName
    {
        get => Configuration.GetThis(fallback: "");
        set => Configuration.SetThisObsolete(value);
    }

    #endregion


    protected internal override void SetupProvideOut() => ProvideOut(GetList);


    private IImmutableList<IEntity> GetList() 
    {
        var l = Log.Fn<IImmutableList<IEntity>>();
        Configuration.Parse();
        l.A($"get list with type:{TypeName}");

        // Get original from In-Stream
        var source = TryGetIn();
        if (source is null)
            return l.ReturnAsError(Error.TryGetInFailed());

        try
        {
            var appState = appReaders.Get(this)
                ?? throw new ArgumentException("App state could not be retrieved");
            
            var foundType = appState.TryGetContentType(TypeName);
            if (foundType != null) // maybe it doesn't find it!
                return l.Return(source.GetAll(foundType).ToImmutableOpt(), "fast");
        }
        catch (Exception ex)
        {
            l.Ex(ex);
            /* ignore */
        }

        // This is the fallback, probably slower. In this case, it tries to match the name instead of the real type
        // Reason is that many dynamically created content-types won't be known to the cache, so they cannot be found the previous way
        return l.Return(source.GetAll(TypeName).ToImmutableOpt(), "slower");
    }
}
