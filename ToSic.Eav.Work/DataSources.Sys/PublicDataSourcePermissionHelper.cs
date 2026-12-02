using System.Collections.Immutable;
using ToSic.Eav.Apps.Sys;
using ToSic.Eav.Apps.Sys.Permissions;
using ToSic.Eav.Context;
using ToSic.Sys.Context;
using ToSic.Sys.Security.Permissions;

namespace ToSic.Eav.DataSources.Sys;

/// <summary>
/// Help verify user permissions on specific data for data sources which must be publicly accessible in some edit scenarios.
/// </summary>
/// <param name="appCtxFactory"></param>
/// <param name="ctxSvc"></param>
[ShowApiWhenReleased(ShowApiMode.Never)]
public class PublicDataSourcePermissionHelper(
    IContextOfAppFactory appCtxFactory,
    IContextService ctxSvc,
    Generator<MultiPermissionsApp, MultiPermissionsApp.Options> appPermissions,
    Generator<MultiPermissionsTypes, MultiPermissionsTypes.Options> typePermissions)
    : ServiceBase("Ds.PrmHlp", connect: [appCtxFactory, ctxSvc])
{
    public IContextOfApp FindCorrectSecurityContext(IAppIdentityPure dataSourceIdentity)
    {
        // Preserve module permissions from the context prepared by the WebApi.
        // A nested query targeting another app must not inherit those permissions.
        var ctxForPermissions = ctxSvc.Context is IContextOfApp { AppReaderOrNull: { } appInCtx } existingCtx
                                && appInCtx.AppId == dataSourceIdentity.AppId
                                && appInCtx.ZoneId == dataSourceIdentity.ZoneId
            // Use existing context as nothing changes
            ? existingCtx
            // Create a new, clean context with the specified AppId/ZoneId, will not inherit Module context or anything
            : appCtxFactory.Create(dataSourceIdentity);
        return ctxForPermissions;
    }

    public MultiPermissionsApp GetAppPermissions(IAppIdentityPure dataSourceIdentity)
        => appPermissions.New(new() { SiteContext = FindCorrectSecurityContext(dataSourceIdentity), App = dataSourceIdentity });

    public Result MayReadApp(IDataSource dataSource)
    {
        var l = Log.Fn<Result>();
        // App permission checker
        var permCheckApp = GetAppPermissions(dataSource.PureIdentity());

        // First do security check with no-type name
        if (permCheckApp.EnsureAll(GrantSets.ReadSomething) is { Allowed: false } pcResult)
            return l.ReturnAsError(new(
                Allowed: false,
                Errors: dataSource.Error.Create(title: $"No permissions on App, get all entities denied: {pcResult.ErrorMessage}"),
                AllowDraft: false));

        // Check if we provide drafts as well
        var withDrafts = permCheckApp.EnsureAnyReadDraft().Allowed;
        return l.Return(new(true, null, withDrafts));
    }

    public Result MayReadContentType(IDataSource dataSource, string typeName)
    {
        var l = Log.Fn<Result>();
        var ctxForPermissions = FindCorrectSecurityContext(dataSource.PureIdentity());
        var permCheckType = typePermissions.New(new()
        {
            SiteContext = ctxForPermissions,
            App = ctxForPermissions.AppReaderRequired,
            ContentTypes = [typeName]
        });
        if (permCheckType.EnsureAll(GrantSets.ReadSomething).Allowed)
            return l.Return(new(true, null, permCheckType.EnsureAnyReadDraft().Allowed));
        return l.ReturnAsError(new(
            Allowed: false,
            Errors: dataSource.Error.Create(title: $"No permissions for Type {typeName}"),
            AllowDraft: false));
    }

    public record Result(
        bool Allowed,
        IImmutableList<IEntity>? Errors,
        bool AllowDraft);
}
