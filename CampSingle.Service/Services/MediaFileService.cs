using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Sas;
using Microsoft.AspNetCore.Http;
using CampSingle.DataAccess.Data;
using CampSingle.Models.Entities;
using CampSingle.Models.Enums;
using CampSingle.Repository.Interfaces;
using CampSingle.Service.Interfaces;
using CampSingle.Service.Services.BlobStorage;
using Microsoft.EntityFrameworkCore;

namespace CampSingle.Service.Services;

public sealed record MediaAccessDto(Uri Url, DateTimeOffset ExpiresAt);
public sealed record UploadedMediaDto(int MediaId, string ContentUrl, MediaAccessDto Access);

public sealed class MediaFileService(ApplicationDbContext db, IListingMediaRepository listings,
    BlobServiceClient storage, BlobContainerClient container, IBlobStorageService blobStorage)
{
    public const long MaxFileBytes = 100L * 1024 * 1024;

    public async Task<UploadedMediaDto?> UploadAsync(int listingId, string userId,
        Stream input, long length, string fileName, CancellationToken ct)
    {
        if (!await listings.ExistsAsync(listingId, ct)) return null;
        if (!await listings.HasAccessAsync(listingId, userId, true, ct))
            throw new UnauthorizedAccessException();
        if (length <= 0 || length > MaxFileBytes)
            throw new ArgumentException("File must be between 1 byte and 100 MiB.");

        if (!MediaFileTypeCatalog.TryResolve(fileName, out var mediaFile))
            throw new ArgumentException($"File type '{Path.GetExtension(fileName)}' is not supported.");

        var upload = await blobStorage.UploadAsync(
            input, fileName, mediaFile!.ContentType, $"listings/{listingId}", ct);
        var blob = container.GetBlobClient(upload.BlobName);
        var access = await SignAsync(blob, ct);

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var media = new MediaAsset
        {
            ListingCaseId = listingId, UserId = userId, MediaType = mediaFile.MediaType, BlobName = upload.BlobName
        };
        db.MediaAssets.Add(media);
        await db.SaveChangesAsync(ct);
        media.MediaUrl = $"/api/media/{media.Id}/content";
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return new UploadedMediaDto(media.Id, media.MediaUrl, access);
    }

    public async Task<IReadOnlyList<UploadedMediaDto>?> UploadMediaAssetsAsync(
        int listingId,
        string userId,
        IReadOnlyList<IFormFile> files,
        MediaType type,
        CancellationToken ct)
    {
        if (!Enum.IsDefined(type) || type == MediaType.Unspecified)
            throw new ArgumentException("A valid media type is required.", nameof(type));

        if (files.Count == 0)
            throw new ArgumentException("At least one file is required.", nameof(files));

        if (type != MediaType.Picture && files.Count != 1)
            throw new ArgumentException("Only Picture media type allows multiple files.", nameof(files));

        if (!await listings.ExistsAsync(listingId, ct))
            return null;

        if (!await listings.HasAccessAsync(listingId, userId, true, ct))
            throw new UnauthorizedAccessException();

        var uploads = new List<BlobUploadResult>(files.Count);

        try
        {
            foreach (var file in files)
            {
                if (file.Length <= 0 || file.Length > MaxFileBytes)
                    throw new ArgumentException("Each file must be between 1 byte and 100 MiB.");

                if (!MediaFileTypeCatalog.TryResolve(file.FileName, out var supportedFile) ||
                    !IsAllowedForMediaType(type, supportedFile!.MediaType))
                {
                    throw new ArgumentException(
                        $"File '{file.FileName}' is not valid for media type '{type}'.");
                }

                await using var input = file.OpenReadStream();
                uploads.Add(await blobStorage.UploadAsync(
                    input,
                    file.FileName,
                    supportedFile.ContentType,
                    $"listings/{listingId}",
                    ct));
            }

            await using var transaction = db.Database.IsRelational()
                ? await db.Database.BeginTransactionAsync(ct)
                : null;

            var mediaAssets = uploads.Select(upload => new MediaAsset
            {
                ListingCaseId = listingId,
                UserId = userId,
                MediaType = type,
                BlobName = upload.BlobName
            }).ToList();

            db.MediaAssets.AddRange(mediaAssets);
            await db.SaveChangesAsync(ct);

            foreach (var media in mediaAssets)
                media.MediaUrl = $"/api/media/{media.Id}/content";

            await db.SaveChangesAsync(ct);

            if (transaction is not null)
                await transaction.CommitAsync(ct);

            var results = new List<UploadedMediaDto>(mediaAssets.Count);
            foreach (var media in mediaAssets)
            {
                results.Add(new UploadedMediaDto(
                    media.Id,
                    media.MediaUrl,
                    await SignAsync(container.GetBlobClient(media.BlobName!), ct)));
            }

            return results;
        }
        catch
        {
            foreach (var upload in uploads)
            {
                try
                {
                    await blobStorage.DeleteAsync(upload.BlobName, ct);
                }
                catch
                {
                    // Preserve the original upload or database error.
                }
            }

            throw;
        }
    }

    public async Task<MediaAccessDto?> GetAccessAsync(int id, string userId, bool isCompany, CancellationToken ct)
    {
        var media = await db.MediaAssets.AsNoTracking()
            .Where(m => m.Id == id && !m.IsDeleted && !m.ListingCase.IsDeleted)
            .Select(m => new { m.ListingCaseId, m.BlobName }).SingleOrDefaultAsync(ct);
        if (media?.BlobName is null) return null;
        if (!await listings.HasAccessAsync(media.ListingCaseId, userId, isCompany, ct))
            throw new UnauthorizedAccessException();
        return await SignAsync(container.GetBlobClient(media.BlobName), ct);
    }

    public async Task<(Stream Content, string ContentType, string FileName)?> DownloadMediaAssetAsync(
        int id,
        string userId,
        bool isCompany,
        CancellationToken ct)
    {
        var media = await db.MediaAssets.AsNoTracking()
            .Where(m => m.Id == id && !m.IsDeleted && !m.ListingCase.IsDeleted)
            .Select(m => new { m.ListingCaseId, m.MediaUrl, m.BlobName })
            .SingleOrDefaultAsync(ct);

        if (media is null)
            return null;

        if (!await listings.HasAccessAsync(media.ListingCaseId, userId, isCompany, ct))
            throw new UnauthorizedAccessException();

        var blobUrl = !string.IsNullOrWhiteSpace(media.BlobName)
            ? container.GetBlobClient(media.BlobName).Uri.ToString()
            : media.MediaUrl;

        return await blobStorage.DownloadFileAsync(blobUrl, ct);
    }

    private async Task<MediaAccessDto> SignAsync(BlobClient blob, CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        var expires = now.AddMinutes(10);
        var key = await storage.GetUserDelegationKeyAsync(now.AddMinutes(-5), expires.AddMinutes(1), ct);
        var sas = new BlobSasBuilder
        {
            BlobContainerName = container.Name, BlobName = blob.Name,
            Resource = "b", Protocol = SasProtocol.Https, ExpiresOn = expires
        };
        sas.SetPermissions(BlobSasPermissions.Read);
        var uri = new BlobUriBuilder(blob.Uri) { Sas = sas.ToSasQueryParameters(key.Value, storage.AccountName) };
        return new MediaAccessDto(uri.ToUri(), expires);
    }

    private static bool IsAllowedForMediaType(MediaType requested, MediaType detected)
    {
        return requested switch
        {
            MediaType.Picture => detected == MediaType.Picture,
            MediaType.Video => detected == MediaType.Video,
            MediaType.FloorPlan => detected is MediaType.Picture or MediaType.FloorPlan,
            MediaType.VRTour => detected is MediaType.Video or MediaType.VRTour,
            _ => false
        };
    }

}
