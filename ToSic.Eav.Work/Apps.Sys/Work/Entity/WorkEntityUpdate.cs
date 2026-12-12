using ToSic.Eav.Data.Build.Sys;
using ToSic.Eav.Data.Sys.Entities;
using ToSic.Eav.Data.Sys.Save;

namespace ToSic.Eav.Apps.Sys.Work;

[ShowApiWhenReleased(ShowApiMode.Never)]
public class WorkEntityUpdate(
    DataAssembler dataAssembler,
    LazySvc<EntitySaver> entitySaverLazy,
    AppWorkChain<WorkEntitySave> workEntSave)
    : ServiceWithSetup<IAppWorkContext>("AWk.EntUpd", connect: [dataAssembler, entitySaverLazy, workEntSave])
{
    /// <summary>
    /// Update an entity
    /// </summary>
    /// <param name="id"></param>
    /// <param name="values"></param>
    /// <param name="publishing">Optionally specify that it should be a draft change</param>
    public void UpdateParts(int id, Dictionary<string, object> values, EntitySavePublishing publishing) =>
        Log.Do($"id:{id}", () => UpdatePartsFromValues(MyOptions.AppReader.List.TryGetByRepoId(id)!, values!, publishing));

    /// <summary>
    /// Update an entity
    /// </summary>
    /// <param name="id"></param>
    /// <param name="partialEntity"></param>
    /// <param name="publishing">specify that it should be a draft change</param>
    public void UpdateParts(int id, IEntity partialEntity, EntitySavePublishing publishing) =>
        Log.Do($"id:{id}", () => UpdatePartFromEntity(MyOptions.AppReader.List.TryGetByRepoId(id)!, partialEntity, publishing));


    /// <summary>
    /// Update an entity
    /// </summary>
    /// <param name="orig">Original entity to be updated</param>
    /// <param name="values">Dictionary of values to update</param>
    /// <param name="publishing">Optionally specify that it should be a draft change</param>
    internal bool UpdatePartsFromValues(IEntity orig, Dictionary<string, object?> values, EntitySavePublishing publishing)
    {
        var l = Log.Fn<bool>();
        var tempEnt = CreatePartialEntityOld(orig, values);
        if (tempEnt == null)
            return l.ReturnFalse("nothing to import");
        var result = UpdatePartFromEntity(orig, tempEnt, publishing);
        return l.ReturnTrue($"{result}");
    }


    /// <summary>
    /// Update an entity
    /// </summary>
    /// <param name="orig">Original entity to be updated</param>
    /// <param name="partialEntity">Partial Entity to update</param>
    /// <param name="publishing">Optionally specify that it should be a draft change</param>
    private bool UpdatePartFromEntity(IEntity orig, IEntity? partialEntity, EntitySavePublishing? publishing)
    {
        var l = Log.Fn<bool>();
        if (partialEntity == null)
            return l.ReturnFalse("nothing to import");

        var entSaver = workEntSave.New(MyOptions);
        var saveOptions = entSaver.SaveOptions() with
        {
            PreserveUntouchedAttributes = true,
            PreserveUnknownLanguages = true,
            DraftShouldBranch = publishing?.ShouldBranchDrafts ?? false,
        };

        var saveEnt = entitySaverLazy.Value.CreateMergedForSaving(orig, partialEntity, saveOptions);

        entSaver.Save(saveEnt.Entity, saveEnt.Partner);
        return l.ReturnTrue("ok");
    }



    private Entity? CreatePartialEntityOld(IEntity orig, Dictionary<string, object?>? values)
    {
        var l = Log.Fn<Entity>();
        if (values == null || !values.Any())
            return l.ReturnNull("nothing to save");

        return l.Return(dataAssembler.Entity.Create(appId: MyOptions.AppId, contentType: orig.Type, attributes: dataAssembler.AttributeList.Finalize(values!)), "ok");
    }
}
