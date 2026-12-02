using System;
using System.Net;
using Bento.Models;

namespace Bento;

/// <summary>
/// Result of a Bento API call. <see cref="Success"/> is true for a 2xx answer whose body could be read as <typeparamref name="T"/>
/// (an empty body gives <c>default</c> data).
/// </summary>
public class BentoResponse<T>
{
    public bool Success { get; init; }

    /// <summary>The parsed body; <c>default</c> on failure or when the body is empty (for example HTTP 202 or 204).</summary>
    public T? Data { get; init; }

    /// <summary>The error body Bento returned, or a description of why the body could not be read.</summary>
    public string? Error { get; init; }

    public HttpStatusCode StatusCode { get; init; }

    /// <summary>The raw response body, also on success.</summary>
    public string? RawContent { get; init; }

    /// <summary>How long Bento asked to wait (<c>Retry-After</c>), set on 429 and 503 answers.</summary>
    public TimeSpan? RetryAfter { get; init; }
}

/// <summary>Helpers the typed service methods use to turn a <see cref="BentoResponse{T}"/> into data or a <see cref="BentoException"/>.</summary>
public static class BentoResponseExtensions
{
    /// <summary>Returns the data, or throws <see cref="BentoException"/> with the status code and error when the call failed or returned no data.</summary>
    public static T GetDataOrThrow<T>(this BentoResponse<T> response, string operation)
    {
        response.ThrowIfFailed(operation);
        return response.Data ?? throw new BentoException($"{operation}: Bento returned no data", response.StatusCode);
    }

    /// <summary>Throws <see cref="BentoException"/> with the status code and error when the call failed.</summary>
    public static void ThrowIfFailed<T>(this BentoResponse<T> response, string operation)
    {
        if (response == null) throw new ArgumentNullException(nameof(response));
        if (!response.Success)
        {
            var details = string.IsNullOrWhiteSpace(response.Error) ? "no details" : response.Error;
            throw new BentoException($"{operation} failed (HTTP {(int)response.StatusCode}): {details}", response.StatusCode);
        }
    }
}
