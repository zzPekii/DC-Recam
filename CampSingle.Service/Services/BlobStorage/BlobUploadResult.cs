namespace CampSingle.Service.Services.BlobStorage;

public class BlobUploadResult
{
    public string BlobName { get; init; } = string.Empty;

    public string OriginalFileName { get; init; } = string.Empty;

    public string ContentType { get; init; } = string.Empty;

    public long FileSize { get; init; }

    public string Url { get; init; } = string.Empty;
}