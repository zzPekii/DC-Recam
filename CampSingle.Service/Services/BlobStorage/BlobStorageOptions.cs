namespace CampSingle.Service.Services.BlobStorage;

public class BlobStorageOptions
{
    public string ConnectionString { get; set; } = string.Empty;

    public string ContainerName { get; set; } = "listing-media";
}