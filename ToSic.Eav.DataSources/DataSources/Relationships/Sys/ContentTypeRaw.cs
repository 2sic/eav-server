using ToSic.Eav.Data.ContentTypes;
using ToSic.Eav.Data.ContentTypes.Sys;
using ToSic.Eav.Data.Raw;
using ToSic.Eav.Data.Sys.Ancestors;
using ToSic.Eav.Data.Sys.Entities;
using ToSic.Eav.DataFormats.EavLight;

namespace ToSic.Eav.DataSources.Sys;

// Note: do not specify the content type - it would restrict which properties are serialized
//[ContentTypeUse(Type = typeof(ContentType))]
[ContentType(
    Name = "ContentTypeSpecs",
    Guid = "9434ef61-5d89-4abf-9d47-d4093a37ed6f",
    Description = "Content type details",
    Scope = "System"
)]
[PrivateApi]
[ShowApiWhenReleased(ShowApiMode.Never)]
public class ContentTypeRaw(IContentType contentType): IRawEntityAutoConvert
{
    #region Identifiers

    public int Id => contentType.Id;

    public Guid Guid => Guid.TryParse(contentType.NameId, out var guid)
        ? guid
        : Guid.Empty;

    public string NameId => contentType.NameId;

    [ContentTypeTitle]
    public string Name => contentType.Name;

    public string Label => (contentType.DetailsOrNull()?.Label).NullIfNoValue() ?? contentType.Name;

    public string Scope => contentType.Scope;

    #endregion

    //public string? Description => contentType.DetailsOrNull()?.Description;


    [ContentTypeField(Type = ValueTypes.Object)]
    public IContentTypeDetails? Properties => contentType.DetailsOrNull();


    #region Data inside it

    public string? TitleField => contentType.TitleFieldName;

    public required int Items { get; init; }

    public int Fields => contentType.Attributes.Count();

    #endregion




    [ContentTypeField(Type = ValueTypes.Object)]
    public IEnumerable<EavLightEntityReference> Metadata => contentType.Metadata
        .Select(entity => new EavLightEntityReference
        {
            Id = entity.EntityId,
            Title = entity.GetBestTitle(),
            Guid = entity.EntityGuid
        });

    [ContentTypeField(Type = ValueTypes.Object)]
    public PermissionsInfoRawPart Permissions => new(contentType);

    [ContentTypeField(Type = ValueTypes.Object)]
    public EditInfoRawPart EditInfo => new(contentType);

    #region Sharing Content-Type Definitions

    // 2026-12-21 2dm seems old, unused on the client
    //public required bool UsesSharedDef { get; init; }

    public int? SharedDefId => contentType.GetDecorator<IAncestor>()?.Id;

    #endregion

    // 2026-12-21 2dm seems unused on the client
    //public bool IsDynamic => contentType.IsDynamic;

    // 2026-12-21 2dm now unused, as we always provide the EditInfo
    //public string RepositoryType => contentType.RepositoryType.ToString();

    // 2026-12-21 2dm seems unused on the client
    //public string RepositoryAddress => contentType.RepositoryAddress;

    // 2024-10-29 v18.03 2dm disabled, as deprecated, must see if something breaks, but don't really expect it...
    // noticed that it's actually used quite a bit in our internal fields, would have to change that first...
    // I must also assume that it may have been used elsewhere too, but I don't really think so...
    // Used in both ContentTypeRaw and ContentTypeSummary, so we need to keep it in the base class
    // 2026-12-21 2dm - think I got rid of them, now always uses NameId in the client in v23
    //public string StaticName => contentType.NameId; // TODO: This should be removed, but JS code still uses it, so it must be changed first

}