using ToSic.Eav.Metadata;

namespace ToSic.Eav.DataSources.Sys;

/// <summary>
/// Basic info record - just to indicate amount of permissions something has
/// </summary>
/// <param name="Count"></param>
[PrivateApi]
[ShowApiWhenReleased(ShowApiMode.Never)]
public record PermissionsInfoRawPart(int Count)
{
    public PermissionsInfoRawPart(IHasMetadata hasMetadata)
        : this(hasMetadata.Metadata.Permissions.Count()) { }

    public PermissionsInfoRawPart(IMetadata metadata)
        : this(metadata.Permissions.Count()) { }
}