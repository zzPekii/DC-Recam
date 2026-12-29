using CampSingle.Models.Enums;
using CampSingle.Service.Services.BlobStorage;

namespace CampSingle.Tests.Unit.Services;

public sealed class MediaFileTypeCatalogTests
{
    [Theory]
    [InlineData("photo.jpg", MediaType.Image, "image/jpeg")]
    [InlineData("photo.webp", MediaType.Image, "image/webp")]
    [InlineData("photo.heic", MediaType.Image, "image/heic")]
    [InlineData("video.mov", MediaType.Video, "video/quicktime")]
    [InlineData("video.webm", MediaType.Video, "video/webm")]
    [InlineData("tour.glb", MediaType.VirtualReality, "model/gltf-binary")]
    [InlineData("tour.usdz", MediaType.VirtualReality, "model/vnd.usdz+zip")]
    public void TryResolve_SupportedExtension_ReturnsMediaMetadata(
        string fileName,
        MediaType expectedType,
        string expectedContentType)
    {
        var supported = MediaFileTypeCatalog.TryResolve(fileName, out var mediaFile);

        Assert.True(supported);
        Assert.NotNull(mediaFile);
        Assert.Equal(expectedType, mediaFile!.MediaType);
        Assert.Equal(expectedContentType, mediaFile.ContentType);
    }

    [Theory]
    [InlineData("photo.JPG")]
    [InlineData("tour.GLTF")]
    [InlineData("video.MP4")]
    public void TryResolve_IsCaseInsensitive(string fileName)
    {
        Assert.True(MediaFileTypeCatalog.TryResolve(fileName, out _));
    }

    [Theory]
    [InlineData("malware.exe")]
    [InlineData("no-extension")]
    public void TryResolve_UnsupportedExtension_ReturnsFalse(string fileName)
    {
        Assert.False(MediaFileTypeCatalog.TryResolve(fileName, out _));
    }
}
