using System.Text.Json.Serialization;
using ToSic.Eav.Data.Sys;
using ToSic.Eav.Data.Sys.Ancestors;

namespace ToSic.Eav.DataSources.Sys;

/// <summary>
/// Extends common DTOs to inform about it being read-only, and why
/// </summary>
[PrivateApi]
[ShowApiWhenReleased(ShowApiMode.Never)]
public class EditInfoRawPart
{
    public bool ReadOnly { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ReadOnlyMessage { get; init; }

    /// <summary>
    /// Explicit Empty Constructor for deserialization - important
    /// </summary>
    public EditInfoRawPart() {}

    public EditInfoRawPart(IContentType contentType)
    {
        // If entity is null it's probably going to be new, so assume it doesn't have an ancestor
        var hasAncestor = contentType.HasAncestor();
        var isFileBasedWithNegativeIndex = contentType.RepositoryType != RepositoryTypes.Sql;
        ReadOnly = hasAncestor || isFileBasedWithNegativeIndex;
        ReadOnlyMessage = hasAncestor
            ? contentType!.HasPresetAncestor()
                ? "This is a preset ContentType"
                : "This is an inherited ContentType"
            : isFileBasedWithNegativeIndex
                ? "This is not a Content Type in the DB"
                : null;
    }

    public EditInfoRawPart(IEntity? entity)
    {
        if (entity == null)
            return;

        // If entity is null it's probably going to be new, so assume it doesn't have an ancestor
        var hasAncestor = entity.HasAncestor();
        var isFileBasedWithNegativeIndex = entity.EntityId < 0;
        ReadOnly = hasAncestor || isFileBasedWithNegativeIndex;
        ReadOnlyMessage = hasAncestor
            ? "Item is inherited from another App"
            : isFileBasedWithNegativeIndex
                ? "Item is not from DB"
                : null;
    }
}