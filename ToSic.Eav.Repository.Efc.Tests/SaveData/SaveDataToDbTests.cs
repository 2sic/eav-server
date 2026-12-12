using ToSic.Eav.Apps;
using ToSic.Eav.Data;
using ToSic.Eav.Data.Build;
using ToSic.Eav.Data.Build.Sys;
using ToSic.Eav.Data.Sys.Save;
using ToSic.Eav.ImportExport.Integration;
using ToSic.Eav.Persistence.Efc.Sys.Services;
using ToSic.Eav.Repositories;
using ToSic.Eav.Repository.Efc.Sys.DbStorage;
using ToSic.Eav.Testing.Scenarios;
using Xunit.DependencyInjection;

namespace ToSic.Eav.Repository.Efc.Tests.SaveData;

/// <summary>
/// Make various changes and see if they worked - but rollback any changes afterward using transactions.
/// </summary>
[Startup(typeof(StartupTestsApps))]
public class SaveDataToDbTests(DbStorage dbData, Generator<EfcAppLoaderService> appLoadGenerator, IImportExportEnvironment environment, EntitySaver entitySaver, DataAssembler dataAssembler)
    : IClassFixture<DoFixtureStartup<ScenarioBasic>>
{

    [Fact]
    public void LoadOneAndSaveUnchanged()
    {
        var test = new SpecsDataEditing();
        var so = environment.PathsAndOptions.SaveOptions(test.ZoneId);
        dbData.Setup(new(test.ZoneId, test.AppId, null, new()));
        var transaction = dbData.SqlDb.Database.BeginTransaction();

        // load an entity
        var loader1 = appLoadGenerator.New().UseExistingDb(dbData.SqlDb);
        var app1 = loader1.AppStateReaderRawTac(test.AppId);
        var itm1 = app1.List.TryGetOne(test.ExistingItem)!;

        // save it
        dbData.Save(so.AddToAll([itm1]));

        // re-load it
        var loader2 = appLoadGenerator.New().UseExistingDb(dbData.SqlDb); // use existing db context because the transaction is still open
        var app2 = loader2.AppStateReaderRawTac(test.AppId);
        var itm2 = app2.List.TryGetOne(test.ExistingItem);


        // validate that they are still the same!
        Equal(itm1.Attributes.Count, itm2.Attributes.Count);//, "should have same amount of attributes");

        transaction.Rollback();
    }

    [Fact]
    public void LoadOneChangeABitAndSave()
    {
        var test = new SpecsDataEditing();
        var so = environment.PathsAndOptions.SaveOptions(test.ZoneId) with
        {
            PreserveUntouchedAttributes = true,
            PreserveUnknownLanguages = true,
        };

        dbData.Setup(new(test.ZoneId, test.AppId, null, new()));
        var transaction = dbData.SqlDb.Database.BeginTransaction();

        // todo: load a simple, 1 language entity
        var loader1 = appLoadGenerator.New().UseExistingDb(dbData.SqlDb);
        var app1 = loader1.AppStateReaderRawTac(test.AppId);
        var itm1 = app1.List.TryGetOne(test.ExistingItem);

        // todo: make some minor changes
        var itmNewTitle = dataAssembler.CreateEntityTac(appId: test.AppId, entityId: 0, contentType: itm1.Type,
            values: new()
            {
                { test.TitleField, "changed title on " + DateTime.Now }
            });
        var saveEntity = entitySaver.TestCreateMergedForSavingTac(itm1, itmNewTitle, so);

        // save it
        dbData.Save(so.AddToAll([saveEntity]));

        // reload it
        var loader2 = appLoadGenerator.New().UseExistingDb(dbData.SqlDb); // use existing db context because the transaction is still open
        var app2 = loader2.AppStateReaderRawTac(test.AppId);
        var itm2 = app2.List.TryGetOne(test.ExistingItem);


        // todo: validate that they are almost the same, but clearly different
        Equal(itm1.Attributes.Count, itm2.Attributes.Count);//, "should have same amount of attributes");
        NotEqual(itm1.GetBestTitle(), itm2.GetBestTitle());//, "title should have changed");

        transaction.Rollback();
    }

    [Fact]
    public void CreateNewItemAndSave()
    {
        var test = new SpecsDataEditing();
        var ctName = test.ContentTypeName;
        var ctTitle = "wonderful new title " + DateTime.Now;
        var so = environment.PathsAndOptions.SaveOptions(test.ZoneId) with
        {
            PreserveUntouchedAttributes = true,
            PreserveUnknownLanguages = true,
        };

        dbData.Setup(new(test.ZoneId, test.AppId, null, new()));
        var transaction = dbData.SqlDb.Database.BeginTransaction();

        // load content type to start creating an item...
        var loader1 = appLoadGenerator.New().UseExistingDb(dbData.SqlDb);
        var app1 = loader1.AppStateReaderRawTac(test.AppId);
        var ct1 = app1.GetContentTypeTac(ctName);

        var newE = dataAssembler.CreateEntityTac(appId: test.AppId, guid: Guid.NewGuid(), contentType: ct1, values: new()
        {
            { test.TitleField, ctTitle }
        });

        var saveEntity = entitySaver.TestCreateMergedForSavingTac(null, newE, so);

        // save it
        var newId = dbData.Save(so.AddToAll([saveEntity]));

        // reload it
        var loader2 = appLoadGenerator.New().UseExistingDb(dbData.SqlDb); // use existing db context because the transaction is still open
        var app2 = loader2.AppStateReaderRawTac(test.AppId);
        var itm2 = app2.List.TryGetOne(newId.First().Id);

        Equal(ctTitle, itm2.GetBestTitle());//, "title should be loaded as saved" );

        transaction.Rollback();


    }
}