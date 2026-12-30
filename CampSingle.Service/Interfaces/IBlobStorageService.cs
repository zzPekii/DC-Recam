using Microsoft.AspNetCore.Http;
using CampSingle.Service.Services.BlobStorage;

namespace CampSingle.Service.Interfaces;

public interface IBlobStorageService
{
    Task<BlobUploadResult> UploadAsync(
        IFormFile file,
        string? folder = null,
        CancellationToken cancellationToken = default);

    Task<BlobUploadResult> UploadAsync(
        Stream stream,
        string fileName,
        string? contentType = null,
        string? folder = null,
        CancellationToken cancellationToken = default);

    Task<(Stream Content, string ContentType, string FileName)> DownloadFileAsync(
        string blobUrl,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        string blobName,
        CancellationToken cancellationToken = default);

    bool IsSupportedFile(string fileName);
}
