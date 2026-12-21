using ToSic.Eav.Apps.Sys;
using ToSic.Eav.Data.ContentTypes.Sys;
using ToSic.Eav.DataFormats.EavLight;
using ToSic.Eav.DataSources.Sys;
using ToSic.Eav.ImportExport.Json.V1;
using ToSic.Eav.Ui.Edit.Sys.Dto;

namespace ToSic.Eav.Data.ContentTypes.Fields.Sys;

[ContentType(
    Name = "ContentTypeField",
    Guid = "eb891b1c-8505-465f-bc51-461cb47ed9c1",
    Description = "Content type field details",
    Scope = "System"
)]
public class ContentTypeFieldRaw: IRawEntityAutoConvert
{
    public int Id { get; init; }
    public int SortOrder { get; init; }
    public required string Type { get; init; }
    public required string InputType { get; init; }
    
    [ContentTypeTitle]
    public required string StaticName { get; init; }
    
    public bool IsTitle { get; init; }
    public int AttributeId { get; init; }

    [ContentTypeField(Type = ValueTypes.Object)]
    public required IDictionary<string, EavLightEntity> Metadata { get; init; }

    [ContentTypeField(Type = ValueTypes.Object)]
    public required InputTypeInfo? InputTypeConfig { get; init; }

    [ContentTypeField(Type = ValueTypes.Object)]
    public required PermissionsInfoRawPart Permissions { get; init; }

    [JsonPropertyName("imageConfiguration")]
    [ContentTypeField(Type = ValueTypes.Object)]
    public required ContentTypeFieldMetadataDto ImageConfiguration { get; init; }
        
    /// <summary>
    /// Tells the system that it will not save the field value / temporary
    /// </summary>
    /// <remarks>
    /// New in v12.01
    /// </remarks>
    public bool IsEphemeral { get; init; }
        
    /// <summary>
    /// Information if the field has calculations attached
    /// </summary>
    /// <remarks>
    /// New in v12.01
    /// </remarks>
    public bool HasFormulas { get; init; }

    [ContentTypeField(Type = ValueTypes.Object)]
    public required EditInfoAttributeDto EditInfo { get; init; }

    // #SharedFieldDefinition
    public required Guid? Guid { get; init; }

    [ContentTypeField(Type = ValueTypes.Object)]
    public required JsonAttributeSysSettings? SysSettings { get; init; }

    /// <summary>
    /// Short info for the case where we get the fields of many types to show
    /// </summary>
    [ContentTypeField(Type = ValueTypes.Object)]
    public required JsonType? ContentType { get; init; }

    /// <summary>
    /// WIP 16.08 - list the configuration types for a field.
    /// This is so the UI knows what metadata types to request when editing the field.
    /// </summary>
    [ContentTypeField(Type = ValueTypes.Object)]
    public required IDictionary<string, bool> ConfigTypes {get; init; }
}
