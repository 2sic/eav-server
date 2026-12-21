using ToSic.Eav.Apps;
using ToSic.Eav.Data.ContentTypes;
using ToSic.Eav.DataSource.VisualQuery;
using ToSic.Eav.DataSources.Sys;
using ToSic.Eav.Services;

namespace ToSic.Eav.Data.Values.Sys;

[PrivateApi]
[VisualQuery(
    NiceName = "Unique Value Validation",
    NameId = "f5a8f940-8db6-4cda-861c-62e4105ea562",
    NameIds = ["System.UniqueValueValidation"],
    Type = DataSourceType.System,
    Audience = Audience.System,
    DataConfidentiality = DataConfidentiality.Internal,
    UiHint = "Validate one field value for uniqueness"
)]
public class UniqueValueValidation(
    CustomDataSource.Dependencies services,
    PublicDataSourcePermissionHelper prmHelper,
    IAppReaderFactory appReaders,
    IDataSourcesService dataSources)
    : CustomDataSource(services, logName: "Sxc.UnqVal", connect: [appReaders, prmHelper, dataSources])
{
    [Configuration(Fallback = "[QueryString:ContentTypeName]")]
    public string? ContentTypeName => Configuration.GetThis();

    [Configuration(Fallback = "[QueryString:FieldName]")]
    public string? FieldName => Configuration.GetThis();

    [Configuration(Fallback = "[QueryString:Value]")]
    public string? Value => Configuration.GetThis();

    [Configuration(Fallback = "[QueryString:Language]")]
    public string? Language => Configuration.GetThis();

    [Configuration(Fallback = "[QueryString:CurrentEntityGuid]")]
    public string? CurrentEntityGuid => Configuration.GetThis();

    [Configuration(Fallback = "[QueryString:CurrentEntityId]")]
    public string? CurrentEntityId => Configuration.GetThis();

    protected override IEnumerable<IRawData> GetDefault()
    {
        var l = Log.Fn<IEnumerable<IRawData>>($"{ContentTypeName}.{FieldName}");

        var appReader = appReaders.Get(this);
        var currentEntity = TryFindCurrentEntity(appReader);
        var appData = dataSources.CreateDefault(new DataSourceOptions
        {
            AppIdentityOrReader = this,
            LookUp = Configuration.LookUpEngine,
        });

        var pcResult = prmHelper.MayReadContentType(this, ContentTypeName ?? "error-missing-type");
        if (!pcResult.Allowed)
            return l.ReturnAsError([new UniqueValueValidationResult(false, "Error - not allowed", ContentTypeName)]);


        var result = Validate(
            appReader,
            appData,
            new(dataSources, Log),
            new(
                ContentTypeName,
                FieldName,
                Value,
                Language,
                currentEntity
            )
        );

        return l.Return([result], result.IsValid ? "unique" : $"conflict:{result.Id}");
    }

    /// <summary>
    /// Check / current entity which is the one we are checking for - we need it to not track it as duplicate.
    /// </summary>
    /// <param name="appReader"></param>
    /// <returns></returns>
    private IEntity? TryFindCurrentEntity(IAppReader appReader)
    {
        if (Guid.TryParse(CurrentEntityGuid, out var entityGuid))
            return appReader.List.TryGetOne(entityGuid);

        return int.TryParse(CurrentEntityId, out var entityId)
            ? appReader.List.TryGetOne(entityId)
            : null;
    }

    internal static UniqueValueValidationResult Validate(IAppReadContentTypes appReader, IDataSource appData, UniqueValueLookup lookup, ValidationSpecs specs)
    {
        var contentType = string.IsNullOrWhiteSpace(specs.ContentTypeName)
            ? null
            : appReader.TryGetContentType(specs.ContentTypeName!);

        if (contentType == null)
            return new(false, "type-not-found", specs.ContentTypeName);


        var field = ResolveField(contentType, specs.FieldName);
        if (field == null)
            return new(false, "field-not-found", ContentTypeName: contentType.NameId);

        if (!UniqueValueValidationRules.IsUniqueField(field))
            return new(true, "not-applicable", ContentTypeName: contentType.NameId, FieldName: field.Name);

        var normalizedValue = UniqueValueValidationRules.NormalizedValue(field.Type, specs.Value);
        if (normalizedValue == null)
            return new(true, "blank", ContentTypeName: contentType.NameId, FieldName: field.Name);

        var language = specs.Language ?? UniqueValueValidationRules.InvariantLanguage;
        var conflict = lookup.FindConflict(
            appData,
            new(
                contentType.NameId,
                field.Name,
                field.Type,
                normalizedValue,
                specs.CurrentEntity,
                UniqueValueValidationRules.LanguageFilterOrNull(language)
            )
        );

        return conflict == null
            ? new(true, "ok", contentType.NameId, field.Name, normalizedValue, specs.Language)
            : new(false, "duplicate", contentType.NameId, field.Name, normalizedValue, specs.Language, conflict.EntityId, conflict.EntityGuid, conflict.GetBestTitle());
    }

    private static IContentTypeField? ResolveField(IContentType contentType, string? fieldName)
        => string.IsNullOrWhiteSpace(fieldName)
            ? null
            : contentType.Attributes.FirstOrDefault(attribute => attribute.Name.Equals(fieldName, StringComparison.OrdinalIgnoreCase));

}

internal sealed record ValidationSpecs(
    string? ContentTypeName,
    string? FieldName,
    string? Value,
    string? Language = default,
    IEntity? CurrentEntity = default
);

[ContentType(
    Guid = "861573a8-d45c-4805-ae60-996f6909c81f",
    Name = "UniqueValueValidation")]
internal sealed record UniqueValueValidationResult(
    bool IsValid,
    [property: ContentTypeTitle]
    string Reason,
    string? ContentTypeName,
    string? FieldName = default,
    string? Value = default,
    string? Language = default,
    int Id = default,
    Guid Guid = default,
    string? ConflictTitle = default
): IRawEntityAutoConvert;