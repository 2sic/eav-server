using ToSic.Eav.Data.Sys;
using ToSic.Sys.Users;

namespace ToSic.Eav.Apps.Sys.Work;

/// <summary>
/// Get content entities only - in certain cases also configurations.
/// </summary>
[ShowApiWhenReleased(ShowApiMode.Never)]
public class WorkEntitiesContent(IUser user)
    : ServiceWithSetup<IAppDataContext>("ApS.EnRead")
{
    /// <summary>
    /// All content-entities. It does not include system-entity items.
    /// Important: it respects published/unpublished because it's using the Data.
    /// This is primarily meant for entity pickers
    /// </summary>
    public IEnumerable<IEntity> Get()
    {
        var withConfiguration = user.IsSystemAdmin;
        var l = Log.Fn<IEnumerable<IEntity>>($"{nameof(withConfiguration)}: {withConfiguration}");
        var scopes = withConfiguration
            ? [ScopeConstants.Default, ScopeConstants.SystemConfiguration]
            : new[] { ScopeConstants.Default };
        return l.Return(MyOptions.Data.List.Where(e => scopes.Contains(e.Type.Scope)));
    }
}
