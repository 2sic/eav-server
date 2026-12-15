using System;
using System.Net;
using ToSic.Eav.ImportExport.Sys;
using ToSic.Eav.WebApi.Sys.ImportExport;
using ToSic.Sys.Logging;
#if NETFRAMEWORK
using System.Net.Http;
using System.Threading.Tasks;
using System.Web.Http;
#else
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using FileResult = ToSic.Eav.ImportExport.Sys.FileResult;
#endif

namespace ToSic.Eav.WebApi.Tests.ImportExport;

public class ResponseResultTests
{
    [Fact]
    public void FromFile_RejectsMissingFile_InsteadOfEmptySuccess()
        => Throws<ArgumentNullException>(() => ResponseResult.FromFile(null!));

    [Theory]
    [InlineData("Članak 1.json", MimeTypeConstants.Json)]
    [InlineData("2sxc data.xml", MimeTypeConstants.Xml)]
    [InlineData("app.zip", MimeTypeConstants.FallbackType)]
#if NETFRAMEWORK
    public async Task ToHttpResponse_PreservesAttachment_File(string name, string contentType)
#else
    public void ToHttpResponse_PreservesAttachment_File(string name, string contentType)
#endif
    {
        var file = new FileResult { FileName = name, ContentType = contentType, FileBytes = [0, 1, 128, 255] };
        var result = ResponseResult.FromFile(file);

        Same(file, result.File);
#if NETFRAMEWORK
        using var controller = new TestController();
        using var response = result.ToHttpResponse(controller);
        var headers = response.Content.Headers;
        Equal(HttpStatusCode.OK, response.StatusCode);
        Equal("attachment", headers.ContentDisposition.DispositionType);
        Equal(name, headers.ContentDisposition.FileName.Trim('"'));
        Equal(contentType, headers.ContentType.MediaType);
        Equal(file.FileBytes.LongLength, headers.ContentLength);
        Equal(file.FileBytes, await response.Content.ReadAsByteArrayAsync());
#else
        var response = IsType<FileContentResult>(result.ToHttpResponse(new TestController()));
        Equal(name, response.FileDownloadName);
        Equal(contentType, response.ContentType);
        Same(file.FileBytes, response.FileContents);
#endif
    }

    [Fact]
#if NETFRAMEWORK
    public async Task ToHttpResponse_ReturnsEmptySuccess_Ok()
    {
        using var controller = new TestController();
        using var response = ResponseResult.Ok.ToHttpResponse(controller);
        Equal(HttpStatusCode.OK, response.StatusCode);
        Empty(await response.Content.ReadAsByteArrayAsync());
    }
#else
    public void ToHttpResponse_ReturnsEmptySuccess_Ok()
        => IsType<OkResult>(ResponseResult.Ok.ToHttpResponse(new TestController()));
#endif

    [Theory]
    [InlineData("Package failed")]
    [InlineData("")]
    public void ToHttpResponse_ReturnsServerError_Message(string message)
        => AssertError(ResponseResult.Error(message), message);

    [Theory]
    [InlineData(null, "Internal Server Error")]
    [InlineData("Export failed", "Export failed")]
    public void ToHttpResponse_KeepsExceptionPrivate_ReportedFailure(string? message, string expected)
    {
        var exception = new InvalidOperationException("internal details");

        var result = ResponseResult.Error(exception, message);

        Same(exception, result.Exception);
        AssertError(result, expected);
    }

    [Fact]
    public void ToHttpResponse_LogsOriginalFailureOnce_WhenMessageIsPublic()
    {
        var result = ResponseResult.Error(new InvalidOperationException("internal details"), "Export failed");
#if NETFRAMEWORK
        using var controller = new TestController();
        using var response = result.ToHttpResponse(controller);
#else
        var controller = new TestController();
        result.ToHttpResponse(controller);
#endif

        Single(IsType<Log>(controller.Log).Entries, entry => entry.Message?.Contains("internal details") == true);
    }

    private static void AssertError(ResponseResult result, string expected)
    {
#if NETFRAMEWORK
        using var controller = new TestController();
        using var response = result.ToHttpResponse(controller);
        Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        var error = IsType<HttpError>(IsAssignableFrom<ObjectContent>(response.Content).Value);
        Equal(expected, error.Message);
        False(error.ContainsKey("ExceptionMessage"));
#else
        var response = IsType<ObjectResult>(result.ToHttpResponse(new TestController()));
        Equal((int)HttpStatusCode.InternalServerError, response.StatusCode);
        Equal(expected, IsType<ProblemDetails>(response.Value).Detail);
#endif
    }

#if NETFRAMEWORK
    private sealed class TestController : ApiController, IHasLog
    {
        public ILog Log { get; } = new Log("Test");

        public TestController()
        {
            Request = new HttpRequestMessage();
            Configuration = new HttpConfiguration();
        }
    }
#else
    private sealed class TestController : ControllerBase, IHasLog
    {
        public ILog Log { get; } = new Log("Test");

        public TestController() => ControllerContext = new() { HttpContext = new DefaultHttpContext() };
    }
#endif
}
