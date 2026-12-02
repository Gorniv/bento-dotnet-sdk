using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Bento.Models;

namespace Bento.Services;

/// <summary>
/// Workflows (flows) (<see href="https://bentonow.com/docs/workflows_api" />): list them, read one workflow's structure and
/// per-step stats, and propose changes. The API never edits a workflow directly: a proposal waits until a person accepts
/// it in the Flow Builder (there is no API to accept one).
/// </summary>
public interface IBentoWorkflowService
{
    /// <summary>Get Workflows: one page of workflows, as the raw response.</summary>
    /// <param name="page">Page number, from 1; null for the first page.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="page"/> is below 1.</exception>
    Task<BentoResponse<T>> GetWorkflowsAsync<T>(int? page = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get Workflows: one page of workflows with their email templates and stats (name, created_at and email_templates
    /// only; use <see cref="GetWorkflowAsync(string, CancellationToken)"/> for the structure). An empty list means no more pages.
    /// </summary>
    /// <param name="page">Page number, from 1; null for the first page.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="page"/> is below 1.</exception>
    /// <exception cref="BentoException">The call failed.</exception>
    Task<IReadOnlyList<BentoResource<WorkflowAttributes>>> GetWorkflowsAsync(int? page = null, CancellationToken cancellationToken = default);

    /// <summary>Get Workflow: one workflow with its triggers and steps, as the raw response.</summary>
    /// <param name="id">Workflow id from Get Workflows, such as <c>flow_abc123</c>.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="ArgumentException"><paramref name="id"/> is null or blank.</exception>
    Task<BentoResponse<T>> GetWorkflowAsync<T>(string id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get Workflow: one workflow with its status, <c>diagram_revision</c>, triggers and steps; null when Bento answers 404
    /// (the workflow is not in this site).
    /// </summary>
    /// <param name="id">Workflow id from Get Workflows, such as <c>flow_abc123</c>.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="ArgumentException"><paramref name="id"/> is null or blank.</exception>
    /// <exception cref="BentoException">The call failed with another status.</exception>
    Task<BentoResource<WorkflowAttributes>?> GetWorkflowAsync(string id, CancellationToken cancellationToken = default);

    /// <summary>Get Workflow Stats over a rolling window ending now, as the raw response.</summary>
    /// <param name="id">Workflow id.</param>
    /// <param name="days">Window length in days, 1 to 366; null for Bento's default of 30.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="ArgumentException"><paramref name="id"/> is null or blank.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="days"/> is outside 1–366.</exception>
    Task<BentoResponse<T>> GetWorkflowStatsAsync<T>(string id, int? days = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get Workflow Stats: per-step entries and email stats over a rolling window ending now. Node ids match
    /// <see cref="WorkflowNode.Id"/> from Get Workflow. Bento caches the result for about 10 minutes.
    /// </summary>
    /// <param name="id">Workflow id.</param>
    /// <param name="days">Window length in days, 1 to 366; null for Bento's default of 30.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="ArgumentException"><paramref name="id"/> is null or blank.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="days"/> is outside 1–366.</exception>
    /// <exception cref="BentoException">The call failed.</exception>
    Task<WorkflowStats> GetWorkflowStatsAsync(string id, int? days = null, CancellationToken cancellationToken = default);

    /// <summary>Get Workflow Stats for a date range, as the raw response.</summary>
    /// <param name="id">Workflow id.</param>
    /// <param name="startDate">First day of the window; only the date is sent (<c>YYYY-MM-DD</c>).</param>
    /// <param name="endDate">Last day of the window; at most 366 days after <paramref name="startDate"/>.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="ArgumentException">A blank id, or <paramref name="endDate"/> before <paramref name="startDate"/> or more than 366 days after it.</exception>
    Task<BentoResponse<T>> GetWorkflowStatsAsync<T>(string id, DateTime startDate, DateTime endDate, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get Workflow Stats for a date range (<c>start_date</c> and <c>end_date</c>). Bento answers 422 "Invalid date range"
    /// to dates it does not accept.
    /// </summary>
    /// <param name="id">Workflow id.</param>
    /// <param name="startDate">First day of the window; only the date is sent (<c>YYYY-MM-DD</c>).</param>
    /// <param name="endDate">Last day of the window; at most 366 days after <paramref name="startDate"/>.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="ArgumentException">A blank id, or <paramref name="endDate"/> before <paramref name="startDate"/> or more than 366 days after it.</exception>
    /// <exception cref="BentoException">The call failed.</exception>
    Task<WorkflowStats> GetWorkflowStatsAsync(string id, DateTime startDate, DateTime endDate, CancellationToken cancellationToken = default);

    /// <summary>Create Proposal: proposes a change to a workflow, as the raw response.</summary>
    /// <param name="workflowId">Workflow id.</param>
    /// <param name="proposal">Summary, patch and (recommended) base revision.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="ArgumentNullException"><paramref name="proposal"/> is null.</exception>
    /// <exception cref="ArgumentException">A blank id or an invalid proposal (see <see cref="WorkflowProposalRequest.Validate"/>).</exception>
    Task<BentoResponse<T>> CreateProposalAsync<T>(string workflowId, WorkflowProposalRequest proposal, CancellationToken cancellationToken = default);

    /// <summary>
    /// Create Proposal: proposes a change to a workflow and returns the pending proposal (HTTP 201) with its
    /// <c>review_url</c> and <c>warnings</c>. Errors: 404 when the workflow is not in this site; 409 when
    /// <c>base_revision</c> is not the current revision; 422 for an invalid summary or patch, or 20 pending proposals.
    /// The exception's <see cref="BentoException.StatusCode"/> tells them apart; to read the current revision after a 409,
    /// call <see cref="CreateProposalAsync{T}"/> and pass <see cref="BentoResponse{T}.Error"/> to <see cref="WorkflowProposalError.Parse"/>.
    /// </summary>
    /// <param name="workflowId">Workflow id.</param>
    /// <param name="proposal">Summary, patch and (recommended) base revision.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="ArgumentNullException"><paramref name="proposal"/> is null.</exception>
    /// <exception cref="ArgumentException">A blank id or an invalid proposal (see <see cref="WorkflowProposalRequest.Validate"/>).</exception>
    /// <exception cref="BentoException">The call failed.</exception>
    Task<BentoResource<WorkflowProposalAttributes>> CreateProposalAsync(string workflowId, WorkflowProposalRequest proposal,
        CancellationToken cancellationToken = default);

    /// <summary>Get Proposals: a workflow's pending and stale proposals, as the raw response.</summary>
    /// <param name="workflowId">Workflow id.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="ArgumentException"><paramref name="workflowId"/> is null or blank.</exception>
    Task<BentoResponse<T>> GetProposalsAsync<T>(string workflowId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get Proposals: a workflow's <c>pending</c> and <c>stale</c> proposals, oldest first. Accepted, rejected and expired
    /// proposals are not listed; use <see cref="GetProposalAsync(string, string, CancellationToken)"/> for those.
    /// </summary>
    /// <param name="workflowId">Workflow id.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="ArgumentException"><paramref name="workflowId"/> is null or blank.</exception>
    /// <exception cref="BentoException">The call failed.</exception>
    Task<IReadOnlyList<BentoResource<WorkflowProposalAttributes>>> GetProposalsAsync(string workflowId, CancellationToken cancellationToken = default);

    /// <summary>Get Proposal: one proposal in any status, as the raw response.</summary>
    /// <param name="workflowId">Workflow id.</param>
    /// <param name="proposalId">Proposal id, such as <c>prop_4k2m9xQ7tB1nR8cW3vZa</c>.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="ArgumentException">An id is null or blank.</exception>
    Task<BentoResponse<T>> GetProposalAsync<T>(string workflowId, string proposalId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get Proposal: one proposal in any status until it expires (7 days after creation); use it to check whether a person
    /// accepted the change. Null when Bento answers 404 (an unknown or expired proposal, or a workflow not in this site).
    /// </summary>
    /// <param name="workflowId">Workflow id.</param>
    /// <param name="proposalId">Proposal id, such as <c>prop_4k2m9xQ7tB1nR8cW3vZa</c>.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="ArgumentException">An id is null or blank.</exception>
    /// <exception cref="BentoException">The call failed with another status.</exception>
    Task<BentoResource<WorkflowProposalAttributes>?> GetProposalAsync(string workflowId, string proposalId,
        CancellationToken cancellationToken = default);
}
