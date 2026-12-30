using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using CampSingle.Service.Interfaces;
using CampSingle.Service.Services.BlobStorage;
using Microsoft.AspNetCore.Http;

namespace CampSingle.Service.Services;

public sealed class BlobStorageService : IBlobStorageService
{
    public const long MaxFileBytes = 100L * 1024 * 1024;

    private readonly BlobContainerClient _containerClient;

    public BlobStorageService(BlobContainerClient containerClient)
    {
        _containerClient = containerClient
            ?? throw new ArgumentNullException(nameof(containerClient));
    }

    public async Task<BlobUploadResult> UploadAsync(
        IFormFile file,
        string? folder = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(file);

        if (file.Length <= 0)
            throw new ArgumentException("The uploaded file is empty.", nameof(file));
        if (file.Length > MaxFileBytes)
            throw new ArgumentException("The uploaded file exceeds the 100 MiB limit.", nameof(file));

        await using var stream = file.OpenReadStream();
        return await UploadAsync(stream, file.FileName, file.ContentType, folder, cancellationToken);
    }

    public async Task<BlobUploadResult> UploadAsync(
        Stream stream,
        string fileName,
        string? contentType = null,
        string? folder = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(stream);

        if (!stream.CanRead)
            throw new ArgumentException("The provided stream cannot be read.", nameof(stream));
        if (stream.CanSeek && stream.Length > MaxFileBytes)
            throw new ArgumentException("The uploaded file exceeds the 100 MiB limit.", nameof(stream));
        if (string.IsNullOrWhiteSpace(fileName))
            throw new ArgumentException("File name is required.", nameof(fileName));
        if (!MediaFileTypeCatalog.TryResolve(fileName, out var mediaFile))
            throw new InvalidOperationException($"File type '{Path.GetExtension(fileName)}' is not supported.");

        var generatedFileName = $"{Guid.NewGuid():N}{mediaFile!.Extension}";
        var blobName = BuildBlobName(folder, generatedFileName);
        var blob = _containerClient.GetBlobClient(blobName);

        await blob.UploadAsync(stream, new BlobUploadOptions
        {
            HttpHeaders = new BlobHttpHeaders { ContentType = mediaFile.ContentType }
        }, cancellationToken);

        return new BlobUploadResult
        {
            BlobName = blobName,
            OriginalFileName = fileName,
            ContentType = mediaFile.ContentType,
            FileSize = stream.CanSeek ? stream.Length : 0,
            Url = blob.Uri.ToString()
        };
    }

    public async Task<(Stream Content, string ContentType, string FileName)> DownloadFileAsync(
        string blobUrl,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(blobUrl))
            throw new ArgumentException("Blob URL is required.", nameof(blobUrl));

        var blob = ResolveBlob(blobUrl);
        var response = await blob.DownloadStreamingAsync(
            new BlobDownloadOptions(),
            cancellationToken);
        var contentType = response.Value.Details.ContentType;

        if (string.IsNullOrWhiteSpace(contentType))
            contentType = "application/octet-stream";

        var fileName = Path.GetFileName(blob.Name);
        return (response.Value.Content, contentType, fileName);
    }

    public async Task DeleteAsync(string blobName, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(blobName))
            throw new ArgumentException("Blob name is required.", nameof(blobName));

        await _containerClient.GetBlobClient(blobName)
            .DeleteIfExistsAsync(DeleteSnapshotsOption.IncludeSnapshots, cancellationToken: cancellationToken);
    }

    public bool IsSupportedFile(string fileName)
    {
        return MediaFileTypeCatalog.TryResolve(fileName, out _);
    }

    private static string BuildBlobName(string? folder, string fileName)
    {
        if (string.IsNullOrWhiteSpace(folder))
            return fileName;

        return $"{folder.Trim('/').Replace('\\', '/')}/{fileName}";
    }

    private BlobClient ResolveBlob(string blobUrl)
    {
        if (!Uri.TryCreate(blobUrl, UriKind.Absolute, out var uri))
            return _containerClient.GetBlobClient(blobUrl.Trim('/'));

        var containerPath = _containerClient.Uri.AbsolutePath.TrimEnd('/');
        if (!uri.Host.Equals(_containerClient.Uri.Host, StringComparison.OrdinalIgnoreCase) ||
            !uri.AbsolutePath.StartsWith($"{containerPath}/", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("The blob URL does not belong to the configured storage container.", nameof(blobUrl));
        }

        var blobName = Uri.UnescapeDataString(uri.AbsolutePath[(containerPath.Length + 1)..]);
        if (string.IsNullOrWhiteSpace(blobName))
            throw new ArgumentException("The blob URL does not contain a blob name.", nameof(blobUrl));

        return _containerClient.GetBlobClient(blobName);
    }
}
