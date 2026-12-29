using CampSingle.Models.Enums;

namespace CampSingle.Service.Services.BlobStorage;

public sealed record SupportedMediaFile(string Extension, string ContentType, MediaType MediaType);
