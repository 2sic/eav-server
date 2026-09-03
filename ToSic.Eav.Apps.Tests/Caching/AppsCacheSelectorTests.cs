using Microsoft.Extensions.DependencyInjection;
using System.Diagnostics.CodeAnalysis;
using ToSic.Eav.Apps.Sys;
using ToSic.Eav.Apps.Sys.Caching;
using ToSic.Eav.Run.Startup;
using ToSic.Sys.Capabilities.Features;
using ToSic.Sys.Run.Startup;

namespace ToSic.Eav.Apps.Tests.Caching;

public class AppsCacheSelectorTests
{
    private const string Farm = nameof(BuiltInFeatures.WebFarmCache);
    private const string DebugFarm = nameof(BuiltInFeatures.WebFarmCacheDebug);

    [Theory]
    [InlineData(false, false, false, false, AppsCacheManager.DefaultNameId)]
    [InlineData(false, false, true, true, AppsCacheManager.DefaultNameId)]
    [InlineData(true, false, true, true, Farm)]
    [InlineData(false, true, true, true, DebugFarm)]
    [InlineData(true, true, true, true, DebugFarm)]
    public void Value_SelectsFirstEnabledCacheOrPreferredKey(
        bool enableWebFarm,
        bool enableDebug,
        bool registerWebFarm,
        bool registerDebug,
        string expectedKey)
    {
        var features = CreateFeatures(enableWebFarm, enableDebug);
        using var provider = CreateProvider(features, registerWebFarm, registerDebug);
        using var scope = provider.CreateScope();

        var result = scope.ServiceProvider.GetRequiredService<IAppsCacheSelector>().Value;

        Equal(expectedKey, result.NameId);
    }

    [Theory]
    [InlineData(true, false, false, false, Farm)]
    [InlineData(true, false, false, true, Farm)]
    [InlineData(false, true, false, false, DebugFarm)]
    [InlineData(true, true, true, false, DebugFarm)]
    [InlineData(true, true, false, false, DebugFarm)]
    public void Value_ThrowsWhenSelectedCacheIsNotRegistered(
        bool enableWebFarm,
        bool enableDebug,
        bool registerWebFarm,
        bool registerDebug,
        string missingKey)
    {
        var features = CreateFeatures(enableWebFarm, enableDebug);
        using var provider = CreateProvider(features, registerWebFarm, registerDebug);
        using var scope = provider.CreateScope();
        var selector = scope.ServiceProvider.GetRequiredService<IAppsCacheSelector>();

        var exception = Throws<InvalidOperationException>(() => selector.Value);

        Contains($"'{missingKey}'", exception.Message);
    }

    [Fact]
    public void Value_ReevaluatesFeatures_OnlyInNewScope()
    {
        var features = new FakeFeaturesService();
        using var provider = CreateProvider(features, registerWebFarm: true, registerDebug: false);
        using var first = provider.CreateScope();
        var initial = first.ServiceProvider.GetRequiredService<IAppsCacheSelector>().Value;

        features.Enabled.Add(Farm);
        using var next = provider.CreateScope();

        Equal(AppsCacheManager.DefaultNameId, initial.NameId);
        Same(initial, first.ServiceProvider.GetRequiredService<IAppsCacheSelector>().Value);
        Equal(Farm, next.ServiceProvider.GetRequiredService<IAppsCacheSelector>().Value.NameId);
    }

    private static FakeFeaturesService CreateFeatures(bool enableWebFarm, bool enableDebug)
    {
        var features = new FakeFeaturesService();
        if (enableWebFarm)
            features.Enabled.Add(Farm);
        if (enableDebug)
            features.Enabled.Add(DebugFarm);
        return features;
    }

    private static ServiceProvider CreateProvider(ISysFeaturesService features, bool registerWebFarm, bool registerDebug)
    {
        var services = new ServiceCollection()
            .AddSysCoreDiAllTac()
            .AddSingleton(features)
            .AddEavAppsCache();
        if (registerWebFarm)
            services.AddKeyedTransient<IAppsCacheManager>(Farm, (_, _) => new FakeAppsCacheManager(Farm));
        if (registerDebug)
            services.AddKeyedTransient<IAppsCacheManager>(DebugFarm, (_, _) => new FakeAppsCacheManager(DebugFarm));
        return services.BuildServiceProvider(validateScopes: true);
    }

    private sealed class FakeFeaturesService : ISysFeaturesService
    {
        public HashSet<string> Enabled { get; } = [];

        public bool IsEnabled(params Feature[] features) => features.All(feature => Enabled.Contains(feature.NameId));
        public bool IsEnabled(params string[] nameIds) => nameIds.All(Enabled.Contains);
        public bool IsEnabled(Guid guid) => false;
        public bool IsEnabled(IEnumerable<Guid> guids) => false;
        public bool IsEnabled(IEnumerable<Guid> features, string message, [NotNullWhen(false)] out FeaturesDisabledException? exception)
        {
            exception = new(message);
            return false;
        }
        public string MsgMissingSome(params Guid[] ids) => string.Empty;
        public FeatureState? Get(string nameId) => null;
        public IEnumerable<FeatureState> All => [];
        public IEnumerable<FeatureState> UiFeaturesForEditors => [];
        public bool Valid => true;
        public FeatureStatesPersisted? Stored => null;
        public bool UpdateFeatureList(FeatureStatesPersisted newList, IList<FeatureState> sysFeatures) => false;
        public long CacheTimestamp => 0;
        public bool CacheChanged(long dependentTimeStamp) => false;
        public bool CacheIsNotifyOnly => true;
        public string CacheDependencyId => nameof(FakeFeaturesService);
    }

    private sealed class FakeAppsCacheManager(string nameId) : IAppsCacheManager
    {
        public string NameId => nameId;
        public IAppStateCache Get(IAppIdentity app) => throw new NotSupportedException();
        public IReadOnlyDictionary<int, Zone> Zones() => throw new NotSupportedException();
        public int ZoneIdOfApp(int appId) => throw new NotSupportedException();
        public bool Has(IAppIdentity app) => throw new NotSupportedException();
        public void Purge(IAppIdentity app) => throw new NotSupportedException();
        public void PurgeZones() => throw new NotSupportedException();
        public void Update(IAppIdentity app, IEnumerable<int> entities, ILog log) => throw new NotSupportedException();
        public void Add(IAppStateCache appState) => throw new NotSupportedException();
    }
}
