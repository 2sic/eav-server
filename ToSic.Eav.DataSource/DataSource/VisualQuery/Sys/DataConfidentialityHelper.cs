using ToSic.Sys.Context;
using ToSic.Sys.Users;
using ToSic.Sys.Users.Permissions;

namespace ToSic.Eav.DataSource.VisualQuery.Sys;

internal class DataConfidentialityHelper(ILog? parentLog): HelperBase(parentLog, "VQ.DConfCh")
{
    public bool IsAllowed(DataSourceInfo dsi, IContextOfUser? ctx)
    {
        var l = Log.Fn<bool>($"{nameof(dsi)}: {dsi.VisualQuery?.DataConfidentiality}, {nameof(IContextOfUser.User)}: {ctx?.User?.Id}");
        // If no info is available, return false
        if (dsi.VisualQuery == null || ctx?.User == null)
            return l.ReturnFalse();

        // superusers always allowed
        var result = IsAllowed(dsi.VisualQuery.DataConfidentiality, ctx);
        return l.ReturnAndLog(result);
    }

    /// <summary>
    /// Check if a user is allowed to this confidentiality level.
    /// Note that it assumes a correctly built user object, e.g. not null.
    /// ...and having correct properties set - so IsSiteAdmin is expected to be true, if IsSystemAdmin is true, etc.
    /// </summary>
    /// <param name="confidentiality"></param>
    /// <param name="ctx"></param>
    /// <returns></returns>
    public bool IsAllowed(DataConfidentiality confidentiality, IContextOfUser ctx) =>
        confidentiality switch
        {
            // Never should never be allowed
            DataConfidentiality.Never => false,
            // Unknown is never allowed, for safety
            DataConfidentiality.Unknown => ctx.User.IsSystemAdmin,
            // Public is always allowed
            DataConfidentiality.Public => true,
            // System & Secret requires system admin - already handled above, but keeping for clarity
            DataConfidentiality.System => ctx.User.IsSystemAdmin,
            //DataConfidentiality.Secret => user.User.IsSystemAdmin,
            // Confidential requires at least site admin
            DataConfidentiality.Confidential => ctx.User.IsSiteAdmin || ctx.Permissions.IsSiteAdmin,
            // Internal requires at least content editor
            DataConfidentiality.Internal => ctx.User.IsContentEditor || ctx.Permissions.IsContentEditor,
            _ => false
        };
}
