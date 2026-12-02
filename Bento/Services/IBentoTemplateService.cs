using System.Threading;
using System.Threading.Tasks;
using Bento.Models;

namespace Bento.Services;

/// <summary>
/// Email templates (<see href="https://bentonow.com/docs/email_templates_api" />): read and update a template's subject,
/// preview text and HTML, check Liquid by rendering a template, a broadcast or raw HTML as a subscriber, and send a test copy.
/// Templates are shared by sequences, workflows and broadcasts, so an update changes the email everywhere it is used.
/// Render never sends email; to send real email use <see cref="IBentoEmailService"/> or a broadcast.
/// Typed methods throw <see cref="BentoException"/> when Bento answers with an error.
/// </summary>
public interface IBentoTemplateService
{
    /// <summary>Gets one email template with its HTML and stats (<c>GET /v1/fetch/emails/templates/:id</c>).</summary>
    /// <typeparam name="T">Type to read the whole response body as (e.g. <c>JsonElement</c>).</typeparam>
    /// <param name="templateId">Template id.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="System.ArgumentException"><paramref name="templateId"/> is null or empty.</exception>
    Task<BentoResponse<T>> GetTemplateAsync<T>(string templateId, CancellationToken cancellationToken = default);

    /// <summary>Gets one email template with its HTML and stats (<c>GET /v1/fetch/emails/templates/:id</c>).</summary>
    /// <param name="templateId">Template id.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The <c>email_template</c> record (<c>data</c>).</returns>
    /// <exception cref="System.ArgumentException"><paramref name="templateId"/> is null or empty.</exception>
    /// <exception cref="BentoException">Bento answered with an error (404 when the template is not in the site).</exception>
    Task<BentoResource<EmailTemplateAttributes>> GetTemplateAsync(string templateId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates a template's subject, preview text, HTML and/or editor type (<c>PATCH /v1/fetch/emails/templates/:id</c>).
    /// Only the properties set in <paramref name="update"/> change.
    /// </summary>
    /// <typeparam name="T">Type to read the whole response body as.</typeparam>
    /// <param name="templateId">Template id.</param>
    /// <param name="update">The changes; at least one property must be set.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="System.ArgumentNullException"><paramref name="update"/> is null.</exception>
    /// <exception cref="System.ArgumentException">Empty <paramref name="templateId"/>, nothing to update, or an unknown editor type.</exception>
    Task<BentoResponse<T>> UpdateTemplateAsync<T>(string templateId, EmailTemplateUpdate update, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates a template's subject, preview text, HTML and/or editor type (<c>PATCH /v1/fetch/emails/templates/:id</c>).
    /// Only the properties set in <paramref name="update"/> change.
    /// </summary>
    /// <param name="templateId">Template id.</param>
    /// <param name="update">The changes; at least one property must be set.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The updated <c>email_template</c> record.</returns>
    /// <exception cref="System.ArgumentNullException"><paramref name="update"/> is null.</exception>
    /// <exception cref="System.ArgumentException">Empty <paramref name="templateId"/>, nothing to update, or an unknown editor type.</exception>
    /// <exception cref="BentoException">Bento answered with an error (404 unknown template, 422 bad type).</exception>
    Task<BentoResource<EmailTemplateAttributes>> UpdateTemplateAsync(string templateId, EmailTemplateUpdate update,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks the Liquid of a template, a broadcast or raw content and renders it as one subscriber
    /// (<c>POST /v1/fetch/emails/render</c>). Never sends email.
    /// </summary>
    /// <typeparam name="T">Type to read the whole response body as.</typeparam>
    /// <param name="request">Exactly one content source, and optionally the subscriber to render as.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="System.ArgumentNullException"><paramref name="request"/> is null.</exception>
    /// <exception cref="System.ArgumentException">The request breaks a documented rule (see <see cref="EmailRenderRequest.Validate"/>).</exception>
    Task<BentoResponse<T>> RenderEmailAsync<T>(EmailRenderRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks the Liquid of a template, a broadcast or raw content and renders it as one subscriber
    /// (<c>POST /v1/fetch/emails/render</c>). Never sends email. Broken Liquid is not an exception: Bento answers 200 with
    /// <see cref="EmailRenderAttributes.Valid"/> false, the errors, and a null <see cref="EmailRenderAttributes.Rendered"/>.
    /// </summary>
    /// <param name="request">Exactly one content source, and optionally the subscriber to render as.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The <c>email_render</c> record.</returns>
    /// <exception cref="System.ArgumentNullException"><paramref name="request"/> is null.</exception>
    /// <exception cref="System.ArgumentException">The request breaks a documented rule (see <see cref="EmailRenderRequest.Validate"/>).</exception>
    /// <exception cref="BentoException">Bento answered with an error (404 unknown template, broadcast or subscriber; 422 bad source).</exception>
    Task<BentoResource<EmailRenderAttributes>> RenderEmailAsync(EmailRenderRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Renders an email as <see cref="RenderEmailAsync{T}"/> does and sends a test copy to 1 to 5 team or sending-domain
    /// addresses (<c>POST /v1/fetch/emails/test</c>). Test sends count toward the site's daily email preview limit, checked per
    /// recipient: recipients over it are skipped, and Bento answers 429 only when every recipient is over it.
    /// </summary>
    /// <typeparam name="T">Type to read the whole response body as.</typeparam>
    /// <param name="request">Content source and recipients.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="System.ArgumentNullException"><paramref name="request"/> is null.</exception>
    /// <exception cref="System.ArgumentException">The request breaks a documented rule (see <see cref="EmailTestRequest.Validate"/>).</exception>
    Task<BentoResponse<T>> SendTestEmailAsync<T>(EmailTestRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Renders an email as <see cref="RenderEmailAsync(EmailRenderRequest, CancellationToken)"/> does and sends a test copy to
    /// 1 to 5 team or sending-domain addresses (<c>POST /v1/fetch/emails/test</c>). Test sends count toward the site's daily
    /// email preview limit, checked per recipient: recipients over it are left out of
    /// <see cref="EmailTestAttributes.Deliveries"/>, and Bento answers 429 only when every recipient is over it.
    /// </summary>
    /// <param name="request">Content source and recipients.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The <c>email_test</c> record with one delivery per queued recipient.</returns>
    /// <exception cref="System.ArgumentNullException"><paramref name="request"/> is null.</exception>
    /// <exception cref="System.ArgumentException">The request breaks a documented rule (see <see cref="EmailTestRequest.Validate"/>).</exception>
    /// <exception cref="BentoException">
    /// Bento answered with an error: 403 recipient not allowed or team not approved, 404 unknown source or subscriber,
    /// 422 bad recipients or Liquid errors (the message carries Bento's <c>errors</c> list), 429 every recipient over the daily limit.
    /// </exception>
    Task<BentoResource<EmailTestAttributes>> SendTestEmailAsync(EmailTestRequest request, CancellationToken cancellationToken = default);
}
