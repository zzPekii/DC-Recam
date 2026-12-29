namespace CampSingle.Service.Services.BlobStorage;

public static class MediaFileTypeCatalog
{
    private static readonly IReadOnlyDictionary<string, SupportedMediaFile> Files =
        new Dictionary<string, SupportedMediaFile>(StringComparer.OrdinalIgnoreCase)
        {
            [".jpg"] = new(".jpg", "image/jpeg", Models.Enums.MediaType.Image),
            [".jpeg"] = new(".jpeg", "image/jpeg", Models.Enums.MediaType.Image),
            [".png"] = new(".png", "image/png", Models.Enums.MediaType.Image),
            [".gif"] = new(".gif", "image/gif", Models.Enums.MediaType.Image),
            [".webp"] = new(".webp", "image/webp", Models.Enums.MediaType.Image),
            [".bmp"] = new(".bmp", "image/bmp", Models.Enums.MediaType.Image),
            [".tif"] = new(".tif", "image/tiff", Models.Enums.MediaType.Image),
            [".tiff"] = new(".tiff", "image/tiff", Models.Enums.MediaType.Image),
            [".heic"] = new(".heic", "image/heic", Models.Enums.MediaType.Image),
            [".heif"] = new(".heif", "image/heif", Models.Enums.MediaType.Image),
            [".avif"] = new(".avif", "image/avif", Models.Enums.MediaType.Image),
            [".svg"] = new(".svg", "image/svg+xml", Models.Enums.MediaType.Image),
            [".ico"] = new(".ico", "image/x-icon", Models.Enums.MediaType.Image),
            [".mp4"] = new(".mp4", "video/mp4", Models.Enums.MediaType.Video),
            [".mov"] = new(".mov", "video/quicktime", Models.Enums.MediaType.Video),
            [".m4v"] = new(".m4v", "video/x-m4v", Models.Enums.MediaType.Video),
            [".avi"] = new(".avi", "video/x-msvideo", Models.Enums.MediaType.Video),
            [".mkv"] = new(".mkv", "video/x-matroska", Models.Enums.MediaType.Video),
            [".webm"] = new(".webm", "video/webm", Models.Enums.MediaType.Video),
            [".wmv"] = new(".wmv", "video/x-ms-wmv", Models.Enums.MediaType.Video),
            [".flv"] = new(".flv", "video/x-flv", Models.Enums.MediaType.Video),
            [".mpeg"] = new(".mpeg", "video/mpeg", Models.Enums.MediaType.Video),
            [".mpg"] = new(".mpg", "video/mpeg", Models.Enums.MediaType.Video),
            [".3gp"] = new(".3gp", "video/3gpp", Models.Enums.MediaType.Video),
            [".3g2"] = new(".3g2", "video/3gpp2", Models.Enums.MediaType.Video),
            [".ts"] = new(".ts", "video/mp2t", Models.Enums.MediaType.Video),
            [".mts"] = new(".mts", "video/mp2t", Models.Enums.MediaType.Video),
            [".m2ts"] = new(".m2ts", "video/mp2t", Models.Enums.MediaType.Video),
            [".ogv"] = new(".ogv", "video/ogg", Models.Enums.MediaType.Video),
            [".gltf"] = new(".gltf", "model/gltf+json", Models.Enums.MediaType.VirtualReality),
            [".glb"] = new(".glb", "model/gltf-binary", Models.Enums.MediaType.VirtualReality),
            [".usdz"] = new(".usdz", "model/vnd.usdz+zip", Models.Enums.MediaType.VirtualReality),
            [".obj"] = new(".obj", "model/obj", Models.Enums.MediaType.VirtualReality),
            [".fbx"] = new(".fbx", "application/octet-stream", Models.Enums.MediaType.VirtualReality),
            [".dae"] = new(".dae", "model/vnd.collada+xml", Models.Enums.MediaType.VirtualReality),
            [".stl"] = new(".stl", "model/stl", Models.Enums.MediaType.VirtualReality),
            [".ply"] = new(".ply", "application/octet-stream", Models.Enums.MediaType.VirtualReality),
            [".3ds"] = new(".3ds", "application/octet-stream", Models.Enums.MediaType.VirtualReality),
            [".blend"] = new(".blend", "application/octet-stream", Models.Enums.MediaType.VirtualReality),
            [".pdf"] = new(".pdf", "application/pdf", Models.Enums.MediaType.Document)
        };

    public static bool TryResolve(string fileName, out SupportedMediaFile? file)
    {
        return Files.TryGetValue(Path.GetExtension(fileName), out file);
    }
}
