using System.Threading;
using System.Threading.Tasks;
using Bento.Models;

namespace Bento.Services;

/// <summary>
/// Image uploads (<see href="https://bentonow.com/docs/uploads_api" />): upload an image to Bento's email image storage and get a
/// hosted URL to use in a broadcast, email template or sequence email. Uploaded images are public.
/// <para>
/// Limits: PNG, JPEG (<c>.jpg</c>/<c>.jpeg</c>), GIF and WebP only, up to 1 MB, and the extension must match the real format.
/// Each site gets 20 upload requests per day and rejected requests count too, so the SDK checks the file (extension,
/// signature, size) before sending it. Bento does not fetch remote URLs: download the image first.
/// </para>
/// Typed methods throw <see cref="BentoException"/> when Bento answers with an error.
/// </summary>
public interface IBentoUploadService
{
    /// <summary>Uploads one image as base64 JSON (<c>POST /v1/fetch/uploads/images</c>).</summary>
    /// <typeparam name="T">Type to read the whole response body as (e.g. <c>JsonElement</c>).</typeparam>
    /// <param name="content">Image bytes: 1 byte to 1 MB of PNG, JPEG, GIF or WebP.</param>
    /// <param name="filename">File name whose extension matches the format, e.g. <c>hero.png</c>.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="System.ArgumentNullException"><paramref name="content"/> or <paramref name="filename"/> is null.</exception>
    /// <exception cref="System.ArgumentException">
    /// Empty or larger than 1 MB, an extension other than <c>.png</c>, <c>.jpg</c>, <c>.jpeg</c>, <c>.gif</c>, <c>.webp</c>,
    /// or bytes that are not an image of that format.
    /// </exception>
    Task<BentoResponse<T>> UploadImageAsync<T>(byte[] content, string filename, CancellationToken cancellationToken = default);

    /// <summary>Uploads one image as base64 JSON (<c>POST /v1/fetch/uploads/images</c>).</summary>
    /// <param name="content">Image bytes: 1 byte to 1 MB of PNG, JPEG, GIF or WebP.</param>
    /// <param name="filename">File name whose extension matches the format, e.g. <c>hero.png</c>.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The <c>image_upload</c> record with the hosted URL.</returns>
    /// <exception cref="System.ArgumentNullException"><paramref name="content"/> or <paramref name="filename"/> is null.</exception>
    /// <exception cref="System.ArgumentException">
    /// Empty or larger than 1 MB, an extension other than <c>.png</c>, <c>.jpg</c>, <c>.jpeg</c>, <c>.gif</c>, <c>.webp</c>,
    /// or bytes that are not an image of that format.
    /// </exception>
    /// <exception cref="BentoException">Bento answered with an error: 413 too large, 422 format mismatch, 429 daily limit used.</exception>
    Task<BentoResource<ImageUploadAttributes>> UploadImageAsync(byte[] content, string filename, CancellationToken cancellationToken = default);
}
