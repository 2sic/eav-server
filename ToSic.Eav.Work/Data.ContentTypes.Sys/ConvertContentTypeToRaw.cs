using ToSic.Eav.DataSources.Sys;

namespace ToSic.Eav.Data.ContentTypes.Sys;

public class ConvertContentTypeToRaw()
    : ServiceBase("Cnv.TypDto"),
        IConvert<IContentType, ContentTypeRaw>
{
    public bool Debug { get; set; }

    public IEnumerable<ContentTypeRaw> Convert(IEnumerable<IContentType> list)
    {
        var l = Log.Fn<IEnumerable<ContentTypeRaw>>();
        var result = list.Select(i => Convert(i)).ToList();
        return l.Return(result, $"{result.Count}");
    }

    public ContentTypeRaw Convert(IContentType item) => Convert(item, -1);

    private int _convertIteration;

    public ContentTypeRaw Convert(IContentType contentType, int itemCount)
    {
        var l = Log.Fn<ContentTypeRaw>($"for json app:{contentType.AppId}, type:'{contentType.Name}' / '{contentType.NameId}'; iteration: {_convertIteration++}");
        
        var jsonReady = new ContentTypeRaw(contentType)
        {
            Items = itemCount,
        };
        return l.ReturnAsOk(jsonReady);
    }
}
