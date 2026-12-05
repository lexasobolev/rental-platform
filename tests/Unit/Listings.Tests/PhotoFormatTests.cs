using RentalPlatform.Listings.Domain;

namespace RentalPlatform.Listings.Tests;

public class PhotoFormatTests
{
    [Fact]
    public void Detect_Jpeg() => PhotoFormat.Detect([0xFF, 0xD8, 0xFF, 0xE0])!.Value.ContentType.ShouldBe("image/jpeg");

    [Fact]
    public void Detect_Png() =>
        PhotoFormat.Detect([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0])!.Value.Extension.ShouldBe(".png");

    [Fact]
    public void Detect_Webp() =>
        PhotoFormat.Detect("RIFF\0\0\0\0WEBPVP8 "u8)!.Value.ContentType.ShouldBe("image/webp");

    [Fact]
    public void Detect_RejectsOtherFiles()
    {
        PhotoFormat.Detect("GIF89a......"u8).ShouldBeNull();
        PhotoFormat.Detect("%PDF-1.7"u8).ShouldBeNull();
        PhotoFormat.Detect([]).ShouldBeNull();
    }
}
