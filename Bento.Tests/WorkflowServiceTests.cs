using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using Bento.Models;
using Bento.Services;
using Xunit;

namespace Bento.Tests;

public sealed class WorkflowServiceTests
{
    // Response examples from https://bentonow.com/docs/workflows_api
    private const string WorkflowsExample = """
        {
          "data": [
            {
              "id": "wf_123456789",
              "type": "workflow",
              "attributes": {
                "id": "wf_123456789",
                "name": "Onboarding Flow",
                "created_at": "2024-08-06T05:44:04.433Z",
                "email_templates": [
                  { "id": 1234, "subject": "Welcome aboard!", "stats": { "open_rate": 0.52, "click_rate": 0.15 } },
                  { "id": 1235, "subject": "Complete your profile", "stats": { "open_rate": 0.41, "click_rate": 0.09 } }
                ]
              }
            }
          ]
        }
        """;

    private const string WorkflowExample = """
        {
          "data": {
            "id": "flow_abc123",
            "type": "workflow",
            "attributes": {
              "name": "Onboarding",
              "status": "live",
              "created_at": "2026-01-05T09:12:00.000Z",
              "updated_at": "2026-09-20T14:03:00.000Z",
              "diagram_revision": "7f3a9c2e41b8d605",
              "email_templates": [{ "id": 501, "subject": "Welcome to Acme", "stats": { "recipients": 1200, "open_rate": 61.2, "click_rate": 18.4 } }],
              "triggers": [
                { "id": "trigger-1", "type": "simpleEventTrigger", "name": "Signed up", "transitions": [{ "to": "node-email-1" }], "config": { "description": "$signup event" } }
              ],
              "nodes": [
                { "id": "node-email-1", "type": "email_template", "name": "Welcome email", "transitions": [{ "to": "node-delay-1" }], "config": { "email_template_id": "501", "transactional": false }, "email_template": { "id": 501, "subject": "Welcome to Acme" } },
                { "id": "node-delay-1", "type": "delay", "name": "Wait 2 days", "transitions": [{ "to": "node-branch-1" }], "config": { "delay_interval_count": "2", "delay_interval": "days" } },
                { "id": "node-branch-1", "type": "true_falseV2", "name": "Has tag customer?", "transitions": [{ "true": "node-tag-1" }, { "false": "node-email-2" }], "config": { "description": "Tag is customer" } },
                { "id": "node-tag-1", "type": "tag", "name": "Tag onboarded", "transitions": [], "config": { "tag_name": "onboarded" } },
                { "id": "node-email-2", "type": "email_template", "name": "Nudge email", "transitions": [], "config": { "email_template_id": "502" }, "email_template": { "id": 502, "subject": "Still there?" } }
              ]
            }
          }
        }
        """;

    private const string StatsExample = """
        {
          "workflow_id": "flow_abc123",
          "window": { "start": "2026-08-24T00:00:00Z", "end": "2026-09-23T00:00:00Z" },
          "totals": { "node_entries": 4210 },
          "nodes": {
            "node-email-1": { "type": "email_template", "entered": 1200, "email": { "template_id": 501, "sent": 1200, "opened": 734, "clicked": 221, "open_rate": 61.17, "click_rate": 18.42, "unsubscribes": 6, "unique_events": 41 } },
            "node-delay-1": { "type": "delay", "entered": 1187 },
            "node-branch-1": { "type": "true_falseV2", "entered": 1150 },
            "node-tag-1": { "type": "tag", "entered": 402 },
            "node-email-2": { "type": "email_template", "entered": 748, "email": { "template_id": 502, "sent": 748, "opened": 301, "clicked": 64, "open_rate": 40.24, "click_rate": 8.56, "unsubscribes": 9, "unique_events": 12 } },
            "node-seq-1": { "type": "sequence", "entered": 90, "sequence": { "sequence_id": 12, "template_count": 3, "sent": 270, "opened": 120, "clicked": 33, "unsubscribes": 2, "unique_events": 4 } }
          }
        }
        """;

    private const string PatchExample = """
        {
          "add_nodes": [
            { "id": "new-delay-1", "type": "delay", "config": { "delay_interval_count": "2", "delay_interval": "days" }, "insert_after": "node-email-2" },
            { "id": "new-tag-1", "type": "tag", "config": { "tag_name": "onboarded" }, "insert_after": "new-delay-1" }
          ],
          "update_nodes": [
            { "id": "node-delay-1", "config": { "delay_interval_count": "3" } }
          ]
        }
        """;

    private const string ProposalExample = """
        {
          "data": {
            "id": "prop_4k2m9xQ7tB1nR8cW3vZa",
            "type": "workflow_proposal",
            "attributes": {
              "workflow_id": "flow_abc123",
              "summary": "Wait 2 days after the nudge email, then tag the subscriber as onboarded",
              "status": "pending",
              "source": "api",
              "created_by": { "type": "user", "id": 42, "label": "Jane Doe" },
              "base_revision": "7f3a9c2e41b8d605",
              "created_at": "2026-11-17T10:00:00Z",
              "expires_at": "2026-11-24T10:00:00Z",
              "review_url": "https://app.bentonow.com/account/workflows/flow_abc123/edit?proposal=prop_4k2m9xQ7tB1nR8cW3vZa",
              "patch": {
                "add_nodes": [
                  { "id": "new-delay-1", "type": "delay", "config": { "delay_interval_count": "2", "delay_interval": "days" }, "insert_after": "node-email-2" },
                  { "id": "new-tag-1", "type": "tag", "config": { "tag_name": "onboarded" }, "insert_after": "new-delay-1" }
                ],
                "update_nodes": [
                  { "id": "node-delay-1", "config": { "delay_interval_count": "3" } }
                ]
              },
              "warnings": []
            }
          }
        }
        """;

    // The docs elide the first patch ("[ … ]"); empty arrays keep the example valid JSON.
    private const string ProposalsExample = """
        {
          "data": [
            {
              "id": "prop_4k2m9xQ7tB1nR8cW3vZa",
              "type": "workflow_proposal",
              "attributes": {
                "workflow_id": "flow_abc123",
                "summary": "Wait 2 days after the nudge email, then tag the subscriber as onboarded",
                "status": "pending",
                "source": "api",
                "created_by": { "type": "user", "id": 42, "label": "Jane Doe" },
                "base_revision": "7f3a9c2e41b8d605",
                "created_at": "2026-11-17T10:00:00Z",
                "expires_at": "2026-11-24T10:00:00Z",
                "review_url": "https://app.bentonow.com/account/workflows/flow_abc123/edit?proposal=prop_4k2m9xQ7tB1nR8cW3vZa",
                "patch": { "add_nodes": [], "update_nodes": [] }
              }
            },
            {
              "id": "prop_7h1q3wL5dP9sE2gY6uKb",
              "type": "workflow_proposal",
              "attributes": {
                "workflow_id": "flow_abc123",
                "summary": "Remove the nudge email",
                "status": "stale",
                "source": "tanuki",
                "created_by": { "type": "tanuki", "id": 42, "label": "Tanuki" },
                "base_revision": "51be08d4c2a97f13",
                "created_at": "2026-11-15T16:20:00Z",
                "expires_at": "2026-11-22T16:20:00Z",
                "review_url": "https://app.bentonow.com/account/workflows/flow_abc123/edit?proposal=prop_7h1q3wL5dP9sE2gY6uKb",
                "patch": { "remove_nodes": ["node-email-2"] }
              }
            }
          ]
        }
        """;

    private const string ConflictExample = """
        {
          "error": "The flow changed since base_revision",
          "errors": [
            "base_revision 7f3a9c2e41b8d605 is not the flow's current revision 9d04c1e7b3a6f258. Fetch the flow again and rebuild the patch."
          ],
          "revision": "9d04c1e7b3a6f258"
        }
        """;

    private const string Summary = "Wait 2 days after the nudge email, then tag the subscriber as onboarded";

    private static (FakeBento Bento, BentoWorkflowService Service) Create(string? response = null, HttpStatusCode status = HttpStatusCode.OK)
    {
        var bento = new FakeBento();
        if (response != null) bento.Returns(response, status);
        return (bento, new BentoWorkflowService(bento.Client()));
    }

    private static WorkflowPatch DocsPatch => new()
    {
        AddNodes = new List<WorkflowPatchNode>
        {
            new("new-delay-1", "delay")
            {
                Config = new Dictionary<string, object?> { ["delay_interval_count"] = "2", ["delay_interval"] = "days" },
                InsertAfter = "node-email-2"
            },
            new("new-tag-1", "tag") { Config = new { tag_name = "onboarded" }, InsertAfter = "new-delay-1" }
        },
        UpdateNodes = new List<WorkflowPatchNodeUpdate> { new("node-delay-1", new { delay_interval_count = "3" }) }
    };

    private static WorkflowProposalRequest Proposal => new(Summary, DocsPatch) { BaseRevision = "7f3a9c2e41b8d605" };

    [Fact]
    public void Constructor_requires_a_client()
    {
        Assert.Throws<ArgumentNullException>(() => new BentoWorkflowService(null!));
    }

    [Fact]
    public async Task Get_workflows_lists_the_docs_example_and_sends_the_page()
    {
        var (bento, service) = Create(WorkflowsExample);

        var workflows = await service.GetWorkflowsAsync();

        Assert.Equal(HttpMethod.Get, bento.Last.Method);
        Assert.Equal("fetch/workflows?site_uuid=site-1", bento.Last.Path);
        var workflow = Assert.Single(workflows);
        Assert.Equal("wf_123456789", workflow.Id);
        Assert.Equal("workflow", workflow.Type);
        Assert.Equal("Onboarding Flow", workflow.Attributes!.Name);
        Assert.Equal(new DateTimeOffset(2024, 8, 6, 5, 44, 4, 433, TimeSpan.Zero), workflow.Attributes.CreatedAt);
        Assert.Null(workflow.Attributes.Status);
        Assert.Null(workflow.Attributes.Nodes);
        Assert.Equal(new[] { "1234", "1235" }, workflow.Attributes.EmailTemplates!.Select(t => t.Id).ToArray());
        Assert.Equal(0.52, workflow.Attributes.EmailTemplates![0].Stats!.Value.GetProperty("open_rate").GetDouble());

        await service.GetWorkflowsAsync<JsonElement>(2);
        Assert.Equal("fetch/workflows?page=2&site_uuid=site-1", bento.Last.Path);
    }

    [Fact]
    public async Task Get_workflows_rejects_pages_below_one_and_throws_on_failure()
    {
        var (bento, service) = Create("""{"error":"boom"}""", HttpStatusCode.InternalServerError);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.GetWorkflowsAsync(0));
        Assert.Empty(bento.Requests);

        var error = await Assert.ThrowsAsync<BentoException>(() => service.GetWorkflowsAsync());
        Assert.Equal(HttpStatusCode.InternalServerError, error.StatusCode);
    }

    [Fact]
    public async Task Get_workflow_reads_the_structure()
    {
        var (bento, service) = Create(WorkflowExample);

        var workflow = await service.GetWorkflowAsync("flow_abc123");

        Assert.Equal(HttpMethod.Get, bento.Last.Method);
        Assert.Equal("fetch/workflows/flow_abc123?site_uuid=site-1", bento.Last.Path);
        Assert.Equal("flow_abc123", workflow!.Id);
        var attributes = workflow.Attributes!;
        Assert.Equal("Onboarding", attributes.Name);
        Assert.Equal("live", attributes.Status);
        Assert.Equal("7f3a9c2e41b8d605", attributes.DiagramRevision);
        Assert.Equal(new DateTimeOffset(2026, 9, 20, 14, 3, 0, TimeSpan.Zero), attributes.UpdatedAt);
        Assert.Equal(1200, attributes.EmailTemplates![0].Stats!.Value.GetProperty("recipients").GetInt32());

        var trigger = Assert.Single(attributes.Triggers!);
        Assert.Equal("trigger-1", trigger.Id);
        Assert.Equal("simpleEventTrigger", trigger.Type);
        Assert.Equal("Signed up", trigger.Name);
        Assert.Equal("node-email-1", trigger.Transitions!.Value[0].GetProperty("to").GetString());
        Assert.Equal("$signup event", trigger.Config!.Value.GetProperty("description").GetString());

        Assert.Equal(5, attributes.Nodes!.Count);
        var email = attributes.Nodes[0];
        Assert.Equal("email_template", email.Type);
        Assert.Equal("501", email.EmailTemplate!.Id);
        Assert.Equal("Welcome to Acme", email.EmailTemplate.Subject);
        Assert.Null(email.Sequence);
        Assert.Equal("days", attributes.Nodes[1].Config!.Value.GetProperty("delay_interval").GetString());
        Assert.Equal("node-email-2", attributes.Nodes[2].Transitions!.Value[1].GetProperty("false").GetString());
        Assert.Equal(0, attributes.Nodes[3].Transitions!.Value.GetArrayLength());
        Assert.Null(attributes.Nodes[3].EmailTemplate);
    }

    [Fact]
    public async Task Get_workflow_reads_sequence_steps()
    {
        var (_, service) = Create("""
            { "data": { "id": "flow_1", "type": "workflow", "attributes": { "nodes": [
              { "id": "node-seq-1", "type": "sequence", "name": "Drip", "transitions": [], "config": {}, "sequence": { "id": 12, "name": "Welcome Sequence" } }
            ] } } }
            """);

        var workflow = await service.GetWorkflowAsync("flow_1");

        var node = Assert.Single(workflow!.Attributes!.Nodes!);
        Assert.Equal("12", node.Sequence!.Id);
        Assert.Equal("Welcome Sequence", node.Sequence.Name);
    }

    [Fact]
    public async Task Get_workflow_returns_null_on_404_and_throws_on_other_failures()
    {
        var (_, missing) = Create("""{"error":"Not found"}""", HttpStatusCode.NotFound);
        Assert.Null(await missing.GetWorkflowAsync("flow_x"));

        var (_, failing) = Create("""{"error":"boom"}""", HttpStatusCode.InternalServerError);
        var error = await Assert.ThrowsAsync<BentoException>(() => failing.GetWorkflowAsync("flow_x"));
        Assert.Contains("Get workflow", error.Message);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public async Task Workflow_and_proposal_ids_are_required(string? id)
    {
        var (bento, service) = Create(WorkflowExample);

        await Assert.ThrowsAnyAsync<ArgumentException>(() => service.GetWorkflowAsync(id!));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => service.GetWorkflowStatsAsync(id!));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => service.GetWorkflowStatsAsync(id!, new DateTime(2026, 1, 1), new DateTime(2026, 1, 2)));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => service.CreateProposalAsync(id!, Proposal));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => service.GetProposalsAsync(id!));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => service.GetProposalAsync(id!, "prop_1"));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => service.GetProposalAsync("flow_1", id!));
        Assert.Empty(bento.Requests);
    }

    [Fact]
    public async Task Get_workflow_stats_reads_the_funnel()
    {
        var (bento, service) = Create(StatsExample);

        var stats = await service.GetWorkflowStatsAsync("flow_abc123", 30);

        Assert.Equal(HttpMethod.Get, bento.Last.Method);
        Assert.Equal("fetch/workflows/flow_abc123/stats?days=30&site_uuid=site-1", bento.Last.Path);
        Assert.Equal("flow_abc123", stats.WorkflowId);
        Assert.Equal(new DateTimeOffset(2026, 8, 24, 0, 0, 0, TimeSpan.Zero), stats.Window!.Start);
        Assert.Equal(new DateTimeOffset(2026, 9, 23, 0, 0, 0, TimeSpan.Zero), stats.Window.End);
        Assert.Equal(4210, stats.Totals!.NodeEntries);
        Assert.Equal(6, stats.Nodes!.Count);

        var email = stats.Nodes["node-email-1"];
        Assert.Equal("email_template", email.Type);
        Assert.Equal(1200, email.Entered);
        Assert.Equal("501", email.Email!.TemplateId);
        Assert.Equal(1200, email.Email.Sent);
        Assert.Equal(734, email.Email.Opened);
        Assert.Equal(221, email.Email.Clicked);
        Assert.Equal(61.17, email.Email.OpenRate);
        Assert.Equal(18.42, email.Email.ClickRate);
        Assert.Equal(6, email.Email.Unsubscribes);
        Assert.Equal(41, email.Email.UniqueEvents);
        Assert.Null(email.Sequence);

        Assert.Null(stats.Nodes["node-delay-1"].Email);
        Assert.Equal(1187, stats.Nodes["node-delay-1"].Entered);

        var sequence = stats.Nodes["node-seq-1"].Sequence!;
        Assert.Equal("12", sequence.SequenceId);
        Assert.Equal(3, sequence.TemplateCount);
        Assert.Null(sequence.Skipped);
        Assert.Equal(270, sequence.Sent);
        Assert.Equal(4, sequence.UniqueEvents);
    }

    [Fact]
    public async Task Get_workflow_stats_reads_skipped_sequences()
    {
        var (_, service) = Create("""
            { "workflow_id": "flow_1", "nodes": { "node-seq-1": { "type": "sequence", "entered": 5, "sequence": { "sequence_id": 12, "template_count": 25, "skipped": true } } } }
            """);

        var sequence = (await service.GetWorkflowStatsAsync("flow_1")).Nodes!["node-seq-1"].Sequence!;

        Assert.True(sequence.Skipped);
        Assert.Equal(25, sequence.TemplateCount);
        Assert.Null(sequence.Sent);
    }

    [Fact]
    public async Task Get_workflow_stats_defaults_to_bentos_window_and_sends_date_ranges()
    {
        var (bento, service) = Create(StatsExample);

        await service.GetWorkflowStatsAsync<JsonElement>("flow_abc123");
        Assert.Equal("fetch/workflows/flow_abc123/stats?site_uuid=site-1", bento.Last.Path);

        await service.GetWorkflowStatsAsync("flow_abc123", new DateTime(2026, 8, 24, 15, 30, 0), new DateTime(2026, 9, 23));
        Assert.Equal("fetch/workflows/flow_abc123/stats?start_date=2026-08-24&end_date=2026-09-23&site_uuid=site-1", bento.Last.Path);

        await service.GetWorkflowStatsAsync("flow_abc123", 366);
        await service.GetWorkflowStatsAsync("flow_abc123", 1);
        await service.GetWorkflowStatsAsync("flow_abc123", new DateTime(2025, 1, 1), new DateTime(2026, 1, 2));
        await service.GetWorkflowStatsAsync("flow_abc123", new DateTime(2026, 1, 1), new DateTime(2026, 1, 1));
        Assert.Equal(6, bento.Requests.Count);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(367)]
    public async Task Get_workflow_stats_rejects_days_outside_the_limits(int days)
    {
        var (bento, service) = Create(StatsExample);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.GetWorkflowStatsAsync("flow_1", days));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.GetWorkflowStatsAsync<JsonElement>("flow_1", days));
        Assert.Empty(bento.Requests);
    }

    [Fact]
    public async Task Get_workflow_stats_rejects_bad_date_ranges()
    {
        var (bento, service) = Create(StatsExample);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.GetWorkflowStatsAsync("flow_1", new DateTime(2026, 9, 23), new DateTime(2026, 8, 24)));
        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.GetWorkflowStatsAsync("flow_1", new DateTime(2025, 1, 1), new DateTime(2026, 1, 3)));
        Assert.Empty(bento.Requests);
    }

    [Fact]
    public async Task Get_workflow_stats_failure_throws()
    {
        var (_, service) = Create("""{"error":"Invalid date range"}""", HttpStatusCode.UnprocessableEntity);

        var error = await Assert.ThrowsAsync<BentoException>(() => service.GetWorkflowStatsAsync("flow_1", 30));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, error.StatusCode);
        Assert.Contains("Invalid date range", error.Message);
    }

    [Fact]
    public async Task Create_proposal_posts_the_docs_patch_and_reads_the_proposal()
    {
        var (bento, service) = Create(ProposalExample, HttpStatusCode.Created);

        var proposal = await service.CreateProposalAsync("flow_abc123", Proposal);

        Assert.Equal(HttpMethod.Post, bento.Last.Method);
        Assert.Equal("fetch/workflows/flow_abc123/proposals?site_uuid=site-1", bento.Last.Path);
        var body = JsonNode.Parse(bento.Last.Body!)!;
        Assert.Equal("site-1", (string?)body["site_uuid"]);
        Assert.Equal(Summary, (string?)body["proposal"]!["summary"]);
        Assert.Equal("7f3a9c2e41b8d605", (string?)body["proposal"]!["base_revision"]);
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(PatchExample), body["proposal"]!["patch"]),
            body["proposal"]!["patch"]!.ToJsonString());

        Assert.Equal("prop_4k2m9xQ7tB1nR8cW3vZa", proposal.Id);
        Assert.Equal("workflow_proposal", proposal.Type);
        var attributes = proposal.Attributes!;
        Assert.Equal("flow_abc123", attributes.WorkflowId);
        Assert.Equal(Summary, attributes.Summary);
        Assert.Equal("pending", attributes.Status);
        Assert.Equal("api", attributes.Source);
        Assert.Equal("user", attributes.CreatedBy!.Type);
        Assert.Equal("42", attributes.CreatedBy.Id);
        Assert.Equal("Jane Doe", attributes.CreatedBy.Label);
        Assert.Equal("7f3a9c2e41b8d605", attributes.BaseRevision);
        Assert.Equal(new DateTimeOffset(2026, 11, 17, 10, 0, 0, TimeSpan.Zero), attributes.CreatedAt);
        Assert.Equal(new DateTimeOffset(2026, 11, 24, 10, 0, 0, TimeSpan.Zero), attributes.ExpiresAt);
        Assert.Equal("https://app.bentonow.com/account/workflows/flow_abc123/edit?proposal=prop_4k2m9xQ7tB1nR8cW3vZa", attributes.ReviewUrl);
        Assert.Equal(2, attributes.Patch!.Value.GetProperty("add_nodes").GetArrayLength());
        Assert.Equal(0, attributes.Warnings!.Value.GetArrayLength());
    }

    [Fact]
    public async Task Create_proposal_sends_other_patch_objects_and_link_names_as_documented()
    {
        var (bento, service) = Create(ProposalExample, HttpStatusCode.Created);
        using var patch = JsonDocument.Parse("""{ "remove_nodes": ["node-email-2"] }""");

        await service.CreateProposalAsync<JsonElement>("flow_abc123", new WorkflowProposalRequest("Remove the nudge email", patch.RootElement));

        var sent = bento.Last.Json.GetProperty("proposal");
        Assert.Equal("node-email-2", sent.GetProperty("patch").GetProperty("remove_nodes")[0].GetString());
        Assert.False(sent.TryGetProperty("base_revision", out _));

        await service.CreateProposalAsync("flow_abc123", new WorkflowProposalRequest("Relink", new WorkflowPatch
        {
            AddLinks = new List<WorkflowPatchLink> { new("node-branch-1") { To = "node-tag-1", FromPort = "bottom_0" } },
            RemoveLinks = new List<WorkflowPatchLink> { new("node-delay-1") },
            MoveNodes = new List<WorkflowPatchMove> { new("node-tag-1") { MoveAfter = "node-email-2" } }
        }));

        var links = bento.Last.Json.GetProperty("proposal").GetProperty("patch");
        Assert.Equal("""{"from":"node-branch-1","to":"node-tag-1","fromPort":"bottom_0"}""", links.GetProperty("add_links")[0].GetRawText());
        Assert.Equal("""{"from":"node-delay-1"}""", links.GetProperty("remove_links")[0].GetRawText());
        Assert.Equal("""{"id":"node-tag-1","move_after":"node-email-2"}""", links.GetProperty("move_nodes")[0].GetRawText());
        Assert.False(links.TryGetProperty("add_nodes", out _));
    }

    public static TheoryData<int> InvalidProposals => new() { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9 };

    private static WorkflowProposalRequest InvalidProposal(int index) => index switch
    {
        0 => Proposal with { Summary = "" },
        1 => Proposal with { Summary = null! },
        2 => Proposal with { Summary = new string('a', 501) },
        3 => Proposal with { BaseRevision = " " },
        4 => Proposal with { Patch = null! },
        5 => Proposal with { Patch = new WorkflowPatch() },
        6 => Proposal with { Patch = new WorkflowPatch { RemoveNodes = Enumerable.Range(0, 201).Select(i => $"n{i}").ToList() } },
        7 => Proposal with
        {
            Patch = new WorkflowPatch
            {
                UpdateNodes = new List<WorkflowPatchNodeUpdate> { new("node-1", new { html = new string('x', 64 * 1024) }) }
            }
        },
        8 => Proposal with { Patch = """{"remove_nodes":["a"]}""" },
        _ => Proposal with { Patch = default(JsonElement) }
    };

    [Theory]
    [MemberData(nameof(InvalidProposals))]
    public async Task Create_proposal_rejects_invalid_proposals_before_sending(int index)
    {
        var (bento, service) = Create(ProposalExample, HttpStatusCode.Created);
        var proposal = InvalidProposal(index);

        await Assert.ThrowsAsync<ArgumentException>(() => service.CreateProposalAsync("flow_1", proposal));
        await Assert.ThrowsAsync<ArgumentException>(() => service.CreateProposalAsync<JsonElement>("flow_1", proposal));
        Assert.Empty(bento.Requests);
    }

    [Fact]
    public async Task Create_proposal_accepts_the_limits()
    {
        var (bento, service) = Create(ProposalExample, HttpStatusCode.Created);

        // 500 characters, one of them an emoji (two UTF-16 units).
        await service.CreateProposalAsync("flow_1", Proposal with { Summary = new string('a', 499) + "\U0001F680" });
        await service.CreateProposalAsync("flow_1", Proposal with
        {
            Patch = new WorkflowPatch { RemoveNodes = Enumerable.Range(0, 200).Select(i => $"n{i}").ToList() }
        });

        Assert.Equal(2, bento.Requests.Count);
    }

    [Fact]
    public async Task Create_proposal_requires_a_proposal()
    {
        var (_, service) = Create();

        await Assert.ThrowsAsync<ArgumentNullException>(() => service.CreateProposalAsync("flow_1", null!));
    }

    [Fact]
    public async Task Create_proposal_conflict_throws_and_the_current_revision_can_be_read()
    {
        var (_, service) = Create(ConflictExample, HttpStatusCode.Conflict);

        var error = await Assert.ThrowsAsync<BentoException>(() => service.CreateProposalAsync("flow_abc123", Proposal));
        Assert.Equal(HttpStatusCode.Conflict, error.StatusCode);
        Assert.Contains("9d04c1e7b3a6f258", error.Message);

        var response = await service.CreateProposalAsync<JsonElement>("flow_abc123", Proposal);
        var details = WorkflowProposalError.Parse(response.Error);
        Assert.Equal("The flow changed since base_revision", details!.Error);
        Assert.Equal("9d04c1e7b3a6f258", details.Revision);
        Assert.Single(details.Errors!);

        Assert.Null(WorkflowProposalError.Parse("<html>"));
        Assert.Null(WorkflowProposalError.Parse(null));
    }

    [Fact]
    public async Task Get_proposals_lists_pending_and_stale_proposals()
    {
        var (bento, service) = Create(ProposalsExample);

        var proposals = await service.GetProposalsAsync("flow_abc123");

        Assert.Equal(HttpMethod.Get, bento.Last.Method);
        Assert.Equal("fetch/workflows/flow_abc123/proposals?site_uuid=site-1", bento.Last.Path);
        Assert.Null(bento.Last.Body);
        Assert.Equal(2, proposals.Count);
        Assert.Equal("prop_4k2m9xQ7tB1nR8cW3vZa", proposals[0].Id);
        Assert.Null(proposals[0].Attributes!.Warnings);
        var stale = proposals[1].Attributes!;
        Assert.Equal("stale", stale.Status);
        Assert.Equal("tanuki", stale.Source);
        Assert.Equal("Tanuki", stale.CreatedBy!.Label);
        Assert.Equal("node-email-2", stale.Patch!.Value.GetProperty("remove_nodes")[0].GetString());
    }

    [Fact]
    public async Task Get_proposals_failure_throws()
    {
        var (_, service) = Create("""{"error":"Not found"}""", HttpStatusCode.NotFound);

        var error = await Assert.ThrowsAsync<BentoException>(() => service.GetProposalsAsync("flow_x"));

        Assert.Equal(HttpStatusCode.NotFound, error.StatusCode);
    }

    [Fact]
    public async Task Get_proposal_reads_one_proposal_and_returns_null_on_404()
    {
        var (bento, service) = Create(ProposalExample);

        var proposal = await service.GetProposalAsync("flow_abc123", "prop_4k2m9xQ7tB1nR8cW3vZa");

        Assert.Equal(HttpMethod.Get, bento.Last.Method);
        Assert.Equal("fetch/workflows/flow_abc123/proposals/prop_4k2m9xQ7tB1nR8cW3vZa?site_uuid=site-1", bento.Last.Path);
        Assert.Equal("pending", proposal!.Attributes!.Status);

        var (_, missing) = Create("""{"error":"Not found"}""", HttpStatusCode.NotFound);
        Assert.Null(await missing.GetProposalAsync("flow_abc123", "prop_expired"));

        var (_, failing) = Create("""{"error":"boom"}""", HttpStatusCode.InternalServerError);
        await Assert.ThrowsAsync<BentoException>(() => failing.GetProposalAsync("flow_abc123", "prop_1"));
    }
}
