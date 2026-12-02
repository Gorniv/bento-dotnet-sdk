using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Bento.Models;

namespace Bento.Services;

/// <inheritdoc />
public class BentoWorkflowService : IBentoWorkflowService
{
    /// <summary>Longest stats window Bento accepts, in days.</summary>
    public const int MaxStatsDays = 366;

    private const string Workflows = "fetch/workflows";

    private readonly IBentoClient _client;

    /// <summary>Creates the service over a Bento client.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="client"/> is null.</exception>
    public BentoWorkflowService(IBentoClient client)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> GetWorkflowsAsync<T>(int? page = null, CancellationToken cancellationToken = default)
    {
        if (page < 1) throw new ArgumentOutOfRangeException(nameof(page), page, "Page numbers start at 1.");
        return _client.GetAsync<T>(Workflows, new { page }, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<BentoResource<WorkflowAttributes>>> GetWorkflowsAsync(int? page = null,
        CancellationToken cancellationToken = default)
    {
        var response = await GetWorkflowsAsync<BentoList<BentoResource<WorkflowAttributes>>>(page, cancellationToken).ConfigureAwait(false);
        return response.GetDataOrThrow("Get workflows").Data ?? new List<BentoResource<WorkflowAttributes>>();
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> GetWorkflowAsync<T>(string id, CancellationToken cancellationToken = default) =>
        _client.GetAsync<T>(WorkflowPath(id, nameof(id)), cancellationToken: cancellationToken);

    /// <inheritdoc />
    public async Task<BentoResource<WorkflowAttributes>?> GetWorkflowAsync(string id, CancellationToken cancellationToken = default)
    {
        var response = await GetWorkflowAsync<BentoData<BentoResource<WorkflowAttributes>>>(id, cancellationToken).ConfigureAwait(false);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        return response.GetDataOrThrow("Get workflow").Data;
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> GetWorkflowStatsAsync<T>(string id, int? days = null, CancellationToken cancellationToken = default)
    {
        var path = WorkflowPath(id, nameof(id)) + "/stats";
        if (days < 1 || days > MaxStatsDays)
            throw new ArgumentOutOfRangeException(nameof(days), days, $"days must be between 1 and {MaxStatsDays}.");

        return _client.GetAsync<T>(path, new { days }, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<WorkflowStats> GetWorkflowStatsAsync(string id, int? days = null, CancellationToken cancellationToken = default)
    {
        var response = await GetWorkflowStatsAsync<WorkflowStats>(id, days, cancellationToken).ConfigureAwait(false);
        return response.GetDataOrThrow("Get workflow stats");
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> GetWorkflowStatsAsync<T>(string id, DateTime startDate, DateTime endDate,
        CancellationToken cancellationToken = default)
    {
        var path = WorkflowPath(id, nameof(id)) + "/stats";
        var start = startDate.Date;
        var end = endDate.Date;
        if (end < start)
            throw new ArgumentException("endDate cannot be before startDate.", nameof(endDate));
        if ((end - start).TotalDays > MaxStatsDays)
            throw new ArgumentException($"The date range can be at most {MaxStatsDays} days.", nameof(endDate));

        return _client.GetAsync<T>(path, new
        {
            start_date = start.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            end_date = end.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
        }, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<WorkflowStats> GetWorkflowStatsAsync(string id, DateTime startDate, DateTime endDate,
        CancellationToken cancellationToken = default)
    {
        var response = await GetWorkflowStatsAsync<WorkflowStats>(id, startDate, endDate, cancellationToken).ConfigureAwait(false);
        return response.GetDataOrThrow("Get workflow stats");
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> CreateProposalAsync<T>(string workflowId, WorkflowProposalRequest proposal,
        CancellationToken cancellationToken = default)
    {
        var path = WorkflowPath(workflowId, nameof(workflowId)) + "/proposals";
        if (proposal == null) throw new ArgumentNullException(nameof(proposal));
        proposal.Validate();

        return _client.PostAsync<T>(path, new { proposal }, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<BentoResource<WorkflowProposalAttributes>> CreateProposalAsync(string workflowId, WorkflowProposalRequest proposal,
        CancellationToken cancellationToken = default)
    {
        var response = await CreateProposalAsync<BentoData<BentoResource<WorkflowProposalAttributes>>>(workflowId, proposal, cancellationToken)
            .ConfigureAwait(false);
        return response.GetDataOrThrow("Create workflow proposal").Data
               ?? throw new BentoException("Create workflow proposal: Bento returned no data", response.StatusCode);
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> GetProposalsAsync<T>(string workflowId, CancellationToken cancellationToken = default) =>
        _client.GetAsync<T>(WorkflowPath(workflowId, nameof(workflowId)) + "/proposals", cancellationToken: cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<BentoResource<WorkflowProposalAttributes>>> GetProposalsAsync(string workflowId,
        CancellationToken cancellationToken = default)
    {
        var response = await GetProposalsAsync<BentoList<BentoResource<WorkflowProposalAttributes>>>(workflowId, cancellationToken)
            .ConfigureAwait(false);
        return response.GetDataOrThrow("Get workflow proposals").Data ?? new List<BentoResource<WorkflowProposalAttributes>>();
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> GetProposalAsync<T>(string workflowId, string proposalId, CancellationToken cancellationToken = default)
    {
        var path = WorkflowPath(workflowId, nameof(workflowId)) + "/proposals/";
        if (proposalId == null) throw new ArgumentNullException(nameof(proposalId));
        if (string.IsNullOrWhiteSpace(proposalId)) throw new ArgumentException("Proposal id is required.", nameof(proposalId));

        return _client.GetAsync<T>(path + Uri.EscapeDataString(proposalId), cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public async Task<BentoResource<WorkflowProposalAttributes>?> GetProposalAsync(string workflowId, string proposalId,
        CancellationToken cancellationToken = default)
    {
        var response = await GetProposalAsync<BentoData<BentoResource<WorkflowProposalAttributes>>>(workflowId, proposalId, cancellationToken)
            .ConfigureAwait(false);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        return response.GetDataOrThrow("Get workflow proposal").Data;
    }

    private static string WorkflowPath(string id, string parameterName)
    {
        if (id == null) throw new ArgumentNullException(parameterName);
        if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Workflow id is required.", parameterName);
        return $"{Workflows}/{Uri.EscapeDataString(id)}";
    }
}
