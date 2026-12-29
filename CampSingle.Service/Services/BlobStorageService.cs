using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using CampSingle.Service.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace CampSingle.Service.Services.BlobStorage;

public class BlobStorageService : IBlobStorageService
{
    private readonly BlobContainerClient _containerClient;

    private static readonly HashSet<string> SupportedExtensions =
        new(StringComparer.OrdinalIgnoreCase)
        {
            // Images
            ".jpg",
            ".jpeg",
            ".png",
            ".gif",
            ".webp",
            ".bmp",
            ".tif",
            ".tiff",
            ".heic",
            ".heif",
            ".avif",

            // Videos
            ".mp4",
            ".mov",
            ".avi",
            ".mkv",
            ".webm",
            ".wmv",
            ".m4v",
            ".mpeg",
            ".mpg",
            ".3gp",

            // VR / 3D
            ".gltf",
            ".glb",
            ".usdz",
            ".obj",
            ".fbx",
            ".dae",
            ".stl",
            ".ply",
            ".3ds",

            // Floor plan / document
            ".pdf"
        };

    public BlobStorageService(IOptions<BlobStorageOptions> options)
    {
        if (options == null)
        {
            throw new ArgumentNullException(nameof(options));
        }

        if (string.IsNullOrWhiteSpace(options.Value.ConnectionString))
        {
            throw new InvalidOperationException("Azure Blob Storage connection string is not configured.");
        }

        if (string.IsNullOrWhiteSpace(options.Value.ContainerName))
        {
            throw new InvalidOperationException("Azure Blob Storage container name is not configured.");
        }

        _containerClient = new BlobContainerClient(options.Value.ConnectionString, options.Value.ContainerName);
    }

    public async Task<BlobUploadResult> UploadAsync(IFormFile file, string? folder = null, CancellationToken cancellationToken = default)
    {
        if (file == null)
        {
            throw new ArgumentNullException(nameof(file));
        }

        if (file.Length == 0)
        {
            throw new ArgumentException("The uploaded file is empty.", nameof(file));
        }

        if (!IsSupportedFile(file.FileName))
        {
            throw new InvalidOperationException($"File type '{Path.GetExtension(file.FileName)}' is not supported.");
        }

        await using Stream stream = file.OpenReadStream();

        return await UploadAsync(
            stream,
            file.FileName,
            file.ContentType,
            folder,
            cancellationToken);
    }

    public async Task<BlobUploadResult> UploadAsync(
        Stream stream,
        string fileName,
        string? contentType = null,
        string? folder = null,
        CancellationToken cancellationToken = default)
    {
        if (stream == null)
        {
            throw new ArgumentNullException(nameof(stream));
        }

        if (!stream.CanRead)
        {
            throw new ArgumentException("The provided stream cannot be read.", nameof(stream));
        }

        if (string.IsNullOrWhiteSpace(fileName))
        {
            throw new ArgumentException("File name is required.", nameof(fileName));
        }

        if (!IsSupportedFile(fileName))
        {
            throw new InvalidOperationException($"File type '{Path.GetExtension(fileName)}' is not supported.");
        }

        string extension = Path.GetExtension(fileName).ToLowerInvariant();

        string generatedFileName = $"{Guid.NewGuid():N}{extension}";

        string blobName = BuildBlobName(folder, generatedFileName);

        BlobClient blobClient = _containerClient.GetBlobClient(blobName);

        string resolvedContentType = string.IsNullOrWhiteSpace(contentType) ? GetContentType(extension) : contentType;

        BlobUploadOptions uploadOptions = new()
        {
            HttpHeaders = new BlobHttpHeaders
            {
                ContentType = resolvedContentType
            }
        };

        await blobClient.UploadAsync(stream, uploadOptions, cancellationToken);

        return new BlobUploadResult
        {
            BlobName = blobName,
            OriginalFileName = fileName,
            ContentType = resolvedContentType,
            FileSize = stream.CanSeek ? stream.Length : 0,
            Url = blobClient.Uri.ToString()
        };
    }

    public async Task DeleteAsync(string blobName, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(blobName))
        {
            throw new ArgumentException("Blob name is required.", nameof(blobName));
        }

        BlobClient blobClient = _containerClient.GetBlobClient(blobName);

        await blobClient.DeleteIfExistsAsync(DeleteSnapshotsOption.IncludeSnapshots, cancellationToken: cancellationToken);
    }

    public bool IsSupportedFile(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return false;
        }

        string extension = Path.GetExtension(fileName);

        return !string.IsNullOrWhiteSpace(extension) && SupportedExtensions.Contains(extension);
    }

    private static string BuildBlobName(string? folder, string fileName)
    {
        if (string.IsNullOrWhiteSpace(folder))
        {
            return fileName;
        }

        string normalizedFolder = folder.Trim('/').Replace("\\", "/");

        return $"{normalizedFolder}/{fileName}";
    }

    private static string GetContentType(string extension)
    {
        return extension.ToLowerInvariant() switch
        {
            // Images
            ".jpg" => "image/jpeg",
            ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".gif" => "image/gif",
            ".webp" => "image/webp",
            ".bmp" => "image/bmp",
            ".tif" => "image/tiff",
            ".tiff" => "image/tiff",
            ".heic" => "image/heic",
            ".heif" => "image/heif",
            ".avif" => "image/avif",

            // Videos
            ".mp4" => "video/mp4",
            ".mov" => "video/quicktime",
            ".avi" => "video/x-msvideo",
            ".mkv" => "video/x-matroska",
            ".webm" => "video/webm",
            ".wmv" => "video/x-ms-wmv",
            ".m4v" => "video/x-m4v",
            ".mpeg" => "video/mpeg",
            ".mpg" => "video/mpeg",
            ".3gp" => "video/3gpp",

            // VR / 3D
            ".gltf" => "model/gltf+json",
            ".glb" => "model/gltf-binary",
            ".usdz" => "model/vnd.usdz+zip",
            ".obj" => "model/obj",
            ".fbx" => "application/octet-stream",
            ".dae" => "model/vnd.collada+xml",
            ".stl" => "model/stl",
            ".ply" => "application/octet-stream",
            ".3ds" => "application/octet-stream",

            // Documents
            ".pdf" => "application/pdf",

            _ => "application/octet-stream"
        };
    }
}