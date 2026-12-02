using System.Text.Json.Serialization;

namespace Bento.Models;

/// <summary>
/// Upload Image result (<c>data.type: "image_upload"</c>). The image is public: anyone with <see cref="Url"/> can view it.
/// See <see href="https://bentonow.com/docs/uploads_api#upload-image" />.
/// </summary>
public record ImageUploadAttributes
{
    /// <summary>Public URL of the image; use it as the <c>src</c> of an <c>&lt;img&gt;</c> tag.</summary>
    [JsonPropertyName("url")]
    public string? Url { get; init; }

    /// <summary>Stored file name (Bento keeps letters, numbers, <c>-</c> and <c>_</c>).</summary>
    [JsonPropertyName("filename")]
    public string? Filename { get; init; }

    /// <summary>File size in bytes.</summary>
    [JsonPropertyName("size")]
    public long? Size { get; init; }
}
