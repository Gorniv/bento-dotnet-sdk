using System;
using System.Threading;
using System.Threading.Tasks;
using Bento.Models;

namespace Bento.Services;

/// <inheritdoc />
public class BentoTemplateService : IBentoTemplateService
{
    private const string RenderEndpoint = "fetch/emails/render";
    private const string TestEndpoint = "fetch/emails/test";

    private readonly IBentoClient _client;

    /// <summary>Creates the service over a Bento client.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="client"/> is null.</exception>
    public BentoTemplateService(IBentoClient client)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> GetTemplateAsync<T>(string templateId, CancellationToken cancellationToken = default) =>
        _client.GetAsync<T>(TemplatePath(templateId), cancellationToken: cancellationToken);

    /// <inheritdoc />
    public async Task<BentoResource<EmailTemplateAttributes>> GetTemplateAsync(string templateId, CancellationToken cancellationToken = default)
    {
        var response = await GetTemplateAsync<BentoData<BentoResource<EmailTemplateAttributes>>>(templateId, cancellationToken)
            .ConfigureAwait(false);
        return Unwrap(response, "Get email template");
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> UpdateTemplateAsync<T>(string templateId, EmailTemplateUpdate update,
        CancellationToken cancellationToken = default)
    {
        var path = TemplatePath(templateId);
        if (update == null) throw new ArgumentNullException(nameof(update));
        update.Validate();

        return _client.PatchAsync<T>(path, new { email_template = update }, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<BentoResource<EmailTemplateAttributes>> UpdateTemplateAsync(string templateId, EmailTemplateUpdate update,
        CancellationToken cancellationToken = default)
    {
        var response = await UpdateTemplateAsync<BentoData<BentoResource<EmailTemplateAttributes>>>(templateId, update, cancellationToken)
            .ConfigureAwait(false);
        return Unwrap(response, "Update email template");
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> RenderEmailAsync<T>(EmailRenderRequest request, CancellationToken cancellationToken = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        request.Validate();

        return _client.PostAsync<T>(RenderEndpoint, request, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<BentoResource<EmailRenderAttributes>> RenderEmailAsync(EmailRenderRequest request,
        CancellationToken cancellationToken = default)
    {
        var response = await RenderEmailAsync<BentoData<BentoResource<EmailRenderAttributes>>>(request, cancellationToken)
            .ConfigureAwait(false);
        return Unwrap(response, "Render email");
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> SendTestEmailAsync<T>(EmailTestRequest request, CancellationToken cancellationToken = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        request.Validate();

        return _client.PostAsync<T>(TestEndpoint, request, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<BentoResource<EmailTestAttributes>> SendTestEmailAsync(EmailTestRequest request,
        CancellationToken cancellationToken = default)
    {
        var response = await SendTestEmailAsync<BentoData<BentoResource<EmailTestAttributes>>>(request, cancellationToken)
            .ConfigureAwait(false);
        return Unwrap(response, "Send test email");
    }

    private static string TemplatePath(string templateId)
    {
        if (templateId == null) throw new ArgumentNullException(nameof(templateId));
        if (string.IsNullOrWhiteSpace(templateId)) throw new ArgumentException("Template id cannot be empty.", nameof(templateId));
        return $"fetch/emails/templates/{Uri.EscapeDataString(templateId)}";
    }

    private static TData Unwrap<TData>(BentoResponse<BentoData<TData>> response, string operation) where TData : class =>
        response.GetDataOrThrow(operation).Data ?? throw new BentoException($"{operation}: Bento returned no data", response.StatusCode);
}
