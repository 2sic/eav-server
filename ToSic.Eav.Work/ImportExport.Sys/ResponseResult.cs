namespace ToSic.Eav.ImportExport.Sys;

/// <summary>
/// Outcome of an operation that can return a download, an empty success or a reported failure.
/// Only the endpoint translates this into a platform response.
/// </summary>
[ShowApiWhenReleased(ShowApiMode.Never)]
public sealed record ResponseResult
{
    private ResponseResult() { }

    /// <summary>The prepared file, including its original bytes.</summary>
    public FileResult? File { get; private init; }

    /// <summary>The original exception for a reported failure.</summary>
    public Exception? Exception { get; private init; }

    /// <summary>A failure message intended for the caller.</summary>
    public string? ExceptionMessage { get; private init; }

    /// <summary>Success without a response body.</summary>
    public static ResponseResult Ok { get; } = new();

    /// <summary>Return a file without copying its contents.</summary>
    public static ResponseResult FromFile(FileResult file)
        => new() { File = file ?? throw new ArgumentNullException(nameof(file)) };

    /// <summary>Report an operation failure, including when the message is empty.</summary>
    public static ResponseResult Error(string message)
        => new() { ExceptionMessage = message ?? throw new ArgumentNullException(nameof(message)) };

    /// <summary>Report a failure with an optional client-facing message.</summary>
    public static ResponseResult Error(Exception exception, string? message = null)
        => new()
        {
            Exception = exception ?? throw new ArgumentNullException(nameof(exception)),
            ExceptionMessage = message
        };
}
