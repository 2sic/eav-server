using System.Net;
using ToSic.Eav.ImportExport.Sys;
#if NETFRAMEWORK
using System.Net;
using System.Net.Http;
#endif

namespace ToSic.Eav.WebApi.Sys.ImportExport;

/// <summary>Translates a completed operation at the HTTP boundary.</summary>
[ShowApiWhenReleased(ShowApiMode.Never)]
public static class ResponseResultExtensions
{
    /// <summary>
    /// Use the current controller for request-specific error formatting without retaining it.
    /// </summary>
    public static THttpResponseType ToHttpResponse(this ResponseResult result, TDotNetController controller)
    {
        if (result.File is { } file)
            return file.ToHttpResponse();

        var message = result.ExceptionMessage;
        // ReSharper disable once InvertIf
        if (result.Exception is { } exception)
        {
            // Reported failures do not pass through exception filters. Keep diagnostic details server-side.
            (controller as IHasLog)?.Log.Ex(exception);
            message ??= "Internal Server Error";
        }

#if NETFRAMEWORK
        return message is null
            ? controller.Request.CreateResponse(HttpStatusCode.OK)
            : controller.Request.CreateErrorResponse(HttpStatusCode.InternalServerError, message);
#else
        return message is null
            ? controller.Ok()
            : controller.Problem(message, statusCode: (int)HttpStatusCode.InternalServerError);
#endif
    }


#if NETFRAMEWORK
    /// <summary>
    /// Convert a prepared file to an http response so the client can download it.
    /// </summary>
    /// <param name="file"></param>
    /// <returns>A response-result object according to the specific .net framework.</returns>
    public static THttpResponseType ToHttpResponse(this FileResult file)
    {
        var fileContent = new MemoryStream(file.FileBytes);
        var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new StreamContent(fileContent) };
        response.Content.Headers.ContentType = new(file.ContentType);
        response.Content.Headers.ContentLength = fileContent.Length;
        response.Content.Headers.ContentDisposition = new("attachment")
        {
            FileName = file.FileName
        };
        return response;
    }
#else
    public static THttpResponseType ToHttpResponse(this FileResult file) =>
        new Microsoft.AspNetCore.Mvc.FileContentResult(file.FileBytes, file.ContentType)
        {
            FileDownloadName = file.FileName
        };
#endif
}
