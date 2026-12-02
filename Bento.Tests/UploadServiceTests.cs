using System.Net;
using System.Text.Json;
using Bento.Models;
using Bento.Services;
using Xunit;

namespace Bento.Tests;

public sealed class UploadServiceTests
{
    // Response example from https://bentonow.com/docs/uploads_api
    private const string UploadJson = """
        {
          "data": {
            "id": "3f9a1c7e5b2d4086",
            "type": "image_upload",
            "attributes": {
              "url": "https://bentonow-production-emails.s3.amazonaws.com/uploads/api/2026-11-17/3f9a1c7e5b2d4086/hero.png",
              "filename": "hero.png",
              "size": 48213
            }
          }
        }
        """;

    private static readonly byte[] Png = Image(0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A);
    private static readonly byte[] Jpeg = Image(0xFF, 0xD8, 0xFF, 0xE0);
    private static readonly byte[] Gif = Image(0x47, 0x49, 0x46, 0x38, 0x39, 0x61);
    private static readonly byte[] Webp = Image(0x52, 0x49, 0x46, 0x46, 0x10, 0, 0, 0, 0x57, 0x45, 0x42, 0x50);

    private static byte[] Image(params byte[] signature) => signature.Concat(new byte[] { 1, 2, 3, 4 }).ToArray();

    private static (FakeBento Bento, BentoUploadService Service) Create(string? response = null, HttpStatusCode status = HttpStatusCode.OK)
    {
        var bento = new FakeBento();
        if (response != null) bento.Returns(response, status);
        return (bento, new BentoUploadService(bento.Client(o => o.MaxRetries = 0)));
    }

    [Fact]
    public void Constructor_requires_a_client()
    {
        Assert.Throws<ArgumentNullException>(() => new BentoUploadService(null!));
    }

    [Fact]
    public async Task Upload_posts_base64_json_and_reads_the_documented_example()
    {
        var (bento, service) = Create(UploadJson);

        var upload = await service.UploadImageAsync(Png, "hero.png");

        Assert.Equal(HttpMethod.Post, bento.Last.Method);
        Assert.Equal("fetch/uploads/images?site_uuid=site-1", bento.Last.Path);
        Assert.Equal($$"""{"filename":"hero.png","data":"{{Convert.ToBase64String(Png)}}","site_uuid":"site-1"}""", bento.Last.Body);
        Assert.Equal(Png, Convert.FromBase64String(bento.Last.Json.GetProperty("data").GetString()!));

        Assert.Equal("3f9a1c7e5b2d4086", upload.Id);
        Assert.Equal("image_upload", upload.Type);
        Assert.Equal("https://bentonow-production-emails.s3.amazonaws.com/uploads/api/2026-11-17/3f9a1c7e5b2d4086/hero.png",
            upload.Attributes!.Url);
        Assert.Equal("hero.png", upload.Attributes.Filename);
        Assert.Equal(48213, upload.Attributes.Size);
    }

    public static TheoryData<string, byte[]> AcceptedImages => new()
    {
        { "hero.png", Png },
        { "photo.jpg", Jpeg },
        { "photo.JPEG", Jpeg },
        { "anim.gif", Gif },
        { "pic.webp", Webp },
        { "GIF87a.gif", Image(0x47, 0x49, 0x46, 0x38, 0x37, 0x61) }
    };

    [Theory]
    [MemberData(nameof(AcceptedImages))]
    public async Task Supported_formats_are_sent(string filename, byte[] content)
    {
        var (bento, service) = Create(UploadJson);

        var response = await service.UploadImageAsync<JsonElement>(content, filename);

        Assert.True(response.Success);
        Assert.Equal(filename, bento.Last.Json.GetProperty("filename").GetString());
    }

    [Fact]
    public async Task An_image_of_exactly_1_MB_is_sent()
    {
        var (bento, service) = Create(UploadJson);
        var content = new byte[BentoUploadService.MaxImageBytes];
        Png.CopyTo(content, 0);

        await service.UploadImageAsync(content, "big.png");

        Assert.Single(bento.Requests);
    }

    public static TheoryData<string, byte[], string> RejectedImages => new()
    {
        { "empty", Array.Empty<byte>(), "hero.png" },
        { "over 1 MB", Png.Concat(new byte[1024 * 1024]).ToArray(), "hero.png" },
        { "svg", Image(0x3C, 0x73, 0x76, 0x67), "logo.svg" },
        { "bmp", Image(0x42, 0x4D), "logo.bmp" },
        { "no extension", Png, "hero" },
        { "blank name", Png, " " },
        { "png named jpg", Png, "hero.jpg" },
        { "jpeg named png", Jpeg, "hero.png" },
        { "not a gif", Png, "anim.gif" },
        { "riff that is not webp", Image(0x52, 0x49, 0x46, 0x46, 0x10, 0, 0, 0, 0x57, 0x41, 0x56, 0x45), "pic.webp" },
        { "too short", new byte[] { 0x89, 0x50 }, "hero.png" }
    };

    [Theory]
    [MemberData(nameof(RejectedImages))]
    public async Task Bad_files_are_rejected_before_using_a_daily_upload(string rule, byte[] content, string filename)
    {
        var (bento, service) = Create();

        var error = await Assert.ThrowsAsync<ArgumentException>(() => service.UploadImageAsync(content, filename));

        Assert.False(string.IsNullOrEmpty(error.Message), rule);
        Assert.Empty(bento.Requests);
    }

    [Fact]
    public async Task Content_and_file_name_are_required()
    {
        var (bento, service) = Create();

        await Assert.ThrowsAsync<ArgumentNullException>(() => service.UploadImageAsync(null!, "hero.png"));
        await Assert.ThrowsAsync<ArgumentNullException>(() => service.UploadImageAsync<JsonElement>(Png, null!));
        Assert.Empty(bento.Requests);
    }

    [Theory]
    [InlineData(413, "Image is larger than 1 MB")]
    [InlineData(422, "Extension does not match")]
    [InlineData(429, "Upload limit reached")]
    public async Task Typed_upload_throws_bento_exception_on_errors(int status, string message)
    {
        var (_, service) = Create($$"""{"error":"{{message}}"}""", (HttpStatusCode)status);

        var error = await Assert.ThrowsAsync<BentoException>(() => service.UploadImageAsync(Png, "hero.png"));

        Assert.Equal((HttpStatusCode)status, error.StatusCode);
        Assert.Contains(message, error.Message);
    }
}
