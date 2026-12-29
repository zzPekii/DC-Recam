using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Sas;
using CampSingle.DataAccess.Data;
using CampSingle.Models.Entities;
using CampSingle.Models.Enums;
using CampSingle.Repository.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CampSingle.Service.Services;

public sealed record MediaAccessDto(Uri Url, DateTimeOffset ExpiresAt);
public sealed record UploadedMediaDto(int MediaId, string ContentUrl, MediaAccessDto Access);

public sealed class MediaFileService(ApplicationDbContext db, IListingMediaRepository listings,
    BlobServiceClient storage, BlobContainerClient container)
{
    public const long MaxFileBytes = 100L * 1024 * 1024;

    public async Task<UploadedMediaDto?> UploadAsync(int listingId, string userId,
        Stream input, long length, CancellationToken ct)
    {
        if (!await listings.ExistsAsync(listingId, ct)) return null;
        if (!await listings.HasAccessAsync(listingId, userId, true, ct))
            throw new UnauthorizedAccessException();
        if (length <= 0 || length > MaxFileBytes)
            throw new ArgumentException("File must be between 1 byte and 100 MiB.");

        var (type, extension, mime) = await IdentifyAsync(input, ct);
        var blob = container.GetBlobClient($"listings/{listingId}/{Guid.NewGuid():N}.{extension}");
        var access = await SignAsync(blob, ct);
        await blob.UploadAsync(input, new BlobUploadOptions
        {
            Conditions = new BlobRequestConditions { IfNoneMatch = ETag.All },
            HttpHeaders = new BlobHttpHeaders { ContentType = mime }
        }, ct);

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var media = new MediaAsset
        {
            ListingCaseId = listingId, UserId = userId, MediaType = type, BlobName = blob.Name
        };
        db.MediaAssets.Add(media);
        await db.SaveChangesAsync(ct);
        media.MediaUrl = $"/api/media/{media.Id}/content";
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return new UploadedMediaDto(media.Id, media.MediaUrl, access);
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

    private static async Task<(MediaType, string, string)> IdentifyAsync(Stream input, CancellationToken ct)
    {
        var header = new byte[16];
        var count = await input.ReadAtLeastAsync(header, header.Length, false, ct);
        input.Position = 0;
        if (count >= 3 && header[0] == 255 && header[1] == 216 && header[2] == 255)
            return (MediaType.Image, "jpg", "image/jpeg");
        byte[] png = [137, 80, 78, 71, 13, 10, 26, 10];
        if (count >= 8 && header.AsSpan(0, 8).SequenceEqual(png))
            return (MediaType.Image, "png", "image/png");
        if (count >= 12 && header.AsSpan(4, 4).SequenceEqual("ftyp"u8) &&
            System.Text.Encoding.ASCII.GetString(header, 8, 4) is "isom" or "iso2" or "mp41" or "mp42" or "avc1")
            return (MediaType.Video, "mp4", "video/mp4");
        throw new ArgumentException("Supported file formats are JPEG, PNG and MP4.");
    }
}
