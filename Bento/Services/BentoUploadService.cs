using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Bento.Models;

namespace Bento.Services;

/// <inheritdoc />
public class BentoUploadService : IBentoUploadService
{
    /// <summary>Largest image Bento accepts: 1 MB.</summary>
    public const int MaxImageBytes = 1024 * 1024;

    private const string ImagesEndpoint = "fetch/uploads/images";

    private readonly IBentoClient _client;

    /// <summary>Creates the service over a Bento client.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="client"/> is null.</exception>
    public BentoUploadService(IBentoClient client)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> UploadImageAsync<T>(byte[] content, string filename, CancellationToken cancellationToken = default)
    {
        ValidateImage(content, filename);
        return _client.PostAsync<T>(ImagesEndpoint, new { filename, data = Convert.ToBase64String(content) }, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<BentoResource<ImageUploadAttributes>> UploadImageAsync(byte[] content, string filename,
        CancellationToken cancellationToken = default)
    {
        var response = await UploadImageAsync<BentoData<BentoResource<ImageUploadAttributes>>>(content, filename, cancellationToken)
            .ConfigureAwait(false);
        return response.GetDataOrThrow("Upload image").Data ??
               throw new BentoException("Upload image: Bento returned no data", response.StatusCode);
    }

    /// <summary>
    /// Checks what Bento checks, so a bad file does not use one of the site's 20 daily upload requests: a non-empty image of at
    /// most 1 MB, a PNG, JPEG, GIF or WebP extension, and bytes that start with that format's signature.
    /// </summary>
    private static void ValidateImage(byte[] content, string filename)
    {
        if (content == null) throw new ArgumentNullException(nameof(content));
        if (filename == null) throw new ArgumentNullException(nameof(filename));
        if (string.IsNullOrWhiteSpace(filename)) throw new ArgumentException("File name cannot be empty.", nameof(filename));
        if (content.Length == 0) throw new ArgumentException("The image is empty.", nameof(content));
        if (content.Length > MaxImageBytes)
            throw new ArgumentException($"The image is {content.Length} bytes; Bento accepts at most 1 MB ({MaxImageBytes} bytes).", nameof(content));

        var extension = Path.GetExtension(filename).ToLowerInvariant();
        var matches = extension switch
        {
            ".png" => StartsWith(content, 0, 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A),
            ".jpg" or ".jpeg" => StartsWith(content, 0, 0xFF, 0xD8, 0xFF),
            ".gif" => StartsWith(content, 0, 0x47, 0x49, 0x46, 0x38, 0x37, 0x61) || StartsWith(content, 0, 0x47, 0x49, 0x46, 0x38, 0x39, 0x61),
            ".webp" => StartsWith(content, 0, 0x52, 0x49, 0x46, 0x46) && StartsWith(content, 8, 0x57, 0x45, 0x42, 0x50),
            _ => throw new ArgumentException(
                $"\"{filename}\" is not a PNG, JPEG (.jpg, .jpeg), GIF or WebP file name; Bento accepts only those formats.", nameof(filename))
        };
        if (!matches)
            throw new ArgumentException(
                $"The bytes are not a {extension.TrimStart('.').ToUpperInvariant()} image; Bento rejects files whose extension does not match their format.",
                nameof(content));
    }

    private static bool StartsWith(byte[] content, int offset, params byte[] signature)
    {
        if (content.Length < offset + signature.Length) return false;
        for (var i = 0; i < signature.Length; i++)
        {
            if (content[offset + i] != signature[i]) return false;
        }

        return true;
    }
}
