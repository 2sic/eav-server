using ToSic.Sys.Capabilities.Features;

namespace ToSic.Eav.Apps.Sys.Caching;

/// <inheritdoc/>
[ShowApiWhenReleased(ShowApiMode.Never)]
public class AppsCacheSelector(ISysFeaturesService featuresService, Generator<IAppsCacheManager> appsCache)
    : ServiceBase("Eav.ApChSw", connect: [featuresService]), IAppsCacheSelector
{
    #region Main Value Handling (access static presolved value, optionally reset)

    /// <summary>
    /// Get the current AppsCache - using the name/key from the settings
    /// so that it could be overloaded.
    /// </summary>
    public IAppsCacheManager Value => field
        ??= appsCache.New(GetPreferredKey());

    /// <summary>
    /// An enabled web farm cache requires its matching keyed service.
    /// </summary>
    private string GetPreferredKey()
    {
        if (featuresService.IsEnabled(BuiltInFeatures.WebFarmCacheDebug))
            return BuiltInFeatures.WebFarmCacheDebug.NameId;

        if (featuresService.IsEnabled(BuiltInFeatures.WebFarmCache))
            return BuiltInFeatures.WebFarmCache.NameId;

        return PreferredKey;
    }

    /// <summary>
    /// WIP - currently here to allow testing overrides.
    /// </summary>
    public static string PreferredKey = AppsCacheManager.DefaultNameId;

    #endregion
}
