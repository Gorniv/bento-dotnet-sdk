# Bento .NET SDK

<img align="right" src="https://app.bentonow.com/brand/logoanim.gif" alt="Bento logo animation">

[![NuGet Version](https://img.shields.io/nuget/v/Bento.SDK.svg)](https://www.nuget.org/packages/Bento.SDK/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/Bento.SDK.svg)](https://www.nuget.org/packages/Bento.SDK/)
[![GitHub Release](https://img.shields.io/github/release/bentonow/bento-dotnet-sdk.svg)](https://github.com/bentonow/bento-dotnet-sdk/releases)

## Installation

### Option 1: NuGet Package (Recommended)

Install the SDK via NuGet Package Manager:

```bash
dotnet add package Bento.SDK
```

Or install a specific version:

```bash
dotnet add package Bento.SDK --version 1.0.1
```

Or via Package Manager Console in Visual Studio:

```powershell
Install-Package Bento.SDK
```

### Option 2: Download DLL

1. Download the latest release from [GitHub Releases](https://github.com/bentonow/bento-dotnet-sdk/releases)
2. Extract the ZIP file containing the SDK
3. Add a reference to the SDK in your project file (.csproj):

```xml
<ItemGroup>
    <Reference Include="Bento">
        <HintPath>path/to/extracted/zip/Bento.dll</HintPath>
    </Reference>
</ItemGroup>
```

Alternatively, you can add the reference through Visual Studio.

> [!TIP]
> Need help? Join our [Discord](https://discord.gg/ssXXFRmt5F) or email jesse@bentonow.com for personalized support.

The Bento .NET SDK makes it quick and easy to send emails and track events in your .NET applications. We provide powerful and customizable APIs that can be used out-of-the-box to manage subscribers, track events, and send transactional emails. We also expose low-level APIs so that you can build fully custom experiences.

Get started with our [📚 integration guides](https://bentonow.com/docs), or [📘 browse the SDK reference](https://bentonow.com/docs/subscribers).

# Table of Contents

- [Bento .NET SDK](#bento-net-sdk)
  - [Installation](#installation)
    - [Option 1: NuGet Package (Recommended)](#option-1-nuget-package-recommended)
    - [Option 2: Download DLL](#option-2-download-dll)
- [Table of Contents](#table-of-contents)
  - [Features](#features)
  - [Requirements](#requirements)
  - [Getting started](#getting-started)
    - [Configuration](#configuration)
  - [Usage](#usage)
    - [Event Tracking](#event-tracking)
    - [Subscriber Management](#subscriber-management)
    - [Tag Management](#tag-management)
    - [Field Management](#field-management)
    - [Email Management](#email-management)
      - [Direct Email Sending (API)](#direct-email-sending-api)
      - [Event-Triggered Email with Flows (Recommended)](#event-triggered-email-with-flows-recommended)
    - [Broadcast Management](#broadcast-management)
    - [Stats Management](#stats-management)
    - [Command Management](#command-management)
    - [Experimental Features](#experimental-features)
  - [Examples](#examples)
  - [Things to Know](#things-to-know)
  - [Contributing](#contributing)
  - [License](#license)

## Features

-   **Event Tracking**: Easily track custom events and user behavior in your .NET application
-   **Email Integration**: Send transactional emails via Bento
-   **Subscriber Management**: Import and manage subscribers directly from your .NET app
-   **API Access**: Every endpoint of Bento's REST API (snapshot of 2026-11-17): subscribers, exports, segments, sequences, workflows, templates, broadcasts, stats, chat, push, delivery and data deletion
-   **Reliable**: `CancellationToken` on every call, automatic retry of HTTP 429 (and 503 on GET) honoring `Retry-After`, culture-invariant query strings
-   **.NET-friendly**: Designed to work smoothly with .NET conventions and best practices

## Requirements

-   .NET 8.0+
-   Bento API Keys

## Getting started

### Configuration

1. Add the Bento configuration section to your appsettings.json:

```json
{
    "Bento": {
        "PublishableKey": "bento-publishable-key",
        "SecretKey": "bento-secret-key",
        "SiteUuid": "bento-site-uuid"
    }
}
```

2. Register Bento services in your Program.cs or Startup.cs:

```csharp
using Bento.Extensions;

var builder = WebApplication.CreateBuilder(args);

// Register Bento services
builder.Services.AddBentoClient(builder.Configuration);

// ...or set the options in code
builder.Services.AddBentoClient(options =>
{
    options.PublishableKey = "bento-publishable-key";
    options.SecretKey = "bento-secret-key";
    options.SiteUuid = "bento-site-uuid";
    options.MaxRetries = 2;                              // retries after 429 (and 503 on GET); 0 turns them off
    options.MaxRetryDelay = TimeSpan.FromSeconds(30);    // longer Retry-After values are returned, not waited for
    options.Timeout = TimeSpan.FromSeconds(30);          // per attempt; default is HttpClient's 100 seconds
});
```

### Calling conventions

-   Every call has two forms: `XAsync<T>(...)` returns the raw `BentoResponse<T>` (`Success`, `Data`, `Error`, `StatusCode`, `RawContent`, `RetryAfter`) and never throws on HTTP errors; `XAsync(...)` returns the model, unwraps Bento's `{ "data": ... }` envelope and throws `BentoException` (with `StatusCode`) on failure. Lookups of a single record return `null` when Bento answers 404 or finds nothing.
-   Every method takes an optional `CancellationToken`.
-   The client adds `site_uuid` to every query string and to JSON bodies of POST, PATCH and DELETE. Pass query values raw: the client encodes them once.
-   Batch limits are checked before sending: 1000 subscribers or events, 60 emails, 100 commands, 15 broadcasts per request.

### Services

| Service | Endpoints |
|---|---|
| `IBentoSubscriberService` | find, create, import, search, activity, commands |
| `IBentoExportService` | `fetch/exports`, `fetch/exports/events` (cursor paging, `IAsyncEnumerable` helpers) |
| `IBentoEventService` | `batch/events` |
| `IBentoEmailService` | `batch/emails` |
| `IBentoCommandService` | `fetch/commands` |
| `IBentoTagService` / `IBentoFieldService` | tags (list, create, discard) and fields (list, create) |
| `IBentoBroadcastService` | list, get, create, update broadcasts; authors |
| `IBentoSegmentService` | list, get, match, update segments |
| `IBentoSequenceService` | list sequences, add a sequence email |
| `IBentoWorkflowService` | list, get, stats, proposals |
| `IBentoTemplateService` | get and update templates, render (Liquid check, never sends), test send |
| `IBentoUploadService` | image uploads |
| `IBentoFormService` | form responses |
| `IBentoStatsService` | site, segment, report and ads stats |
| `IBentoDataDeletionService` | `data_deletion_requests` |
| `IBentoDeliveryService` | delivery report and events (Transactional Platform) |
| `IBentoChatService` / `IBentoPushService` | Bento Chat and push notifications |
| `IBentoBlacklistService`, `IBentoValidationService`, `IBentoModerationService`, `IBentoGenderService` | experimental utilities |

### Upgrading from 1.x

-   `IBentoClient` gained `PatchAsync` and `DeleteAsync`, and every method of the client and the services takes a `CancellationToken`: update your fakes and mocks.
-   Typed methods unwrap the `data` envelope and throw `BentoException` on failure instead of returning empty objects or zeros: `FindSubscriberAsync` returns `SubscriberResponse?`, commands return `BentoBatchResult`, `GetTagsAsync()` returns `List<TagResponse>`, `ImportSubscribersResponse.Results`/`Failed` replace `Result`.
-   Search is a GET with query filters (`tags`, `segment_id`, date ranges); blacklist uses `experimental/blacklist`; geolocation is obsolete (Bento always answers `{}`).
-   Query objects use `[JsonPropertyName]` names and culture-invariant values.

## Usage

### Event Tracking

Track custom events in your application:

```csharp
using Bento.Models;
using Bento.Services;

public class ExampleService
{
    private readonly IBentoEventService _eventService;

    public ExampleService(IBentoEventService eventService)
    {
        _eventService = eventService;
    }

    public async Task TrackEventExample()
    {
        var eventRequest = new EventRequest(
            Type: "completed_onboarding",
            Email: "user@example.com",
            Fields: new Dictionary<string, object>
            {
                { "first_name", "John" },
                { "last_name", "Doe" }
            },
            Details: new Dictionary<string, object>
            {
                { "source", "registration" }
            }
        );

        var response = await _eventService.TrackEventAsync<dynamic>(eventRequest);
    }
}
```

### Subscriber Management

Manage subscribers in your Bento account:

```csharp
public class SubscriberExample
{
    private readonly IBentoSubscriberService _subscriberService;

    public SubscriberExample(IBentoSubscriberService subscriberService)
    {
        _subscriberService = subscriberService;
    }

    public async Task SubscriberExamples()
    {
        // Find subscriber
        var findResponse = await _subscriberService.FindSubscriberAsync<dynamic>("test@example.com");

        // Create subscriber
        var subscriberRequest = new SubscriberRequest(
            Email: "test@example.com",
            FirstName: "John",
            LastName: "Doe",
            Tags: new[] { "lead", "mql" }
        );
        var createResponse = await _subscriberService.CreateSubscriberAsync<dynamic>(subscriberRequest);

        // Import subscribers
        var subscribers = new List<SubscriberRequest>
        {
            new(
                Email: "user1@example.com",
                FirstName: "User",
                LastName: "One",
                Tags: new[] { "imported", "test" }
            ),
            new(
                Email: "user2@example.com",
                FirstName: "User",
                LastName: "Two",
                Tags: new[] { "imported", "test" }
            )
        };
        var importResponse = await _subscriberService.ImportSubscribersAsync<dynamic>(subscribers);
    }
}
```

### Tag Management

Manage tags in your Bento account:

```csharp
public class TagExample
{
    private readonly IBentoTagService _tagService;

    public TagExample(IBentoTagService tagService)
    {
        _tagService = tagService;
    }

    public async Task TagExamples()
    {
        // Get all tags
        var getTagsResponse = await _tagService.GetTagsAsync<dynamic>();

        // Create a new tag
        var tagRequest = new TagRequest("new_tag");
        var createTagResponse = await _tagService.CreateTagAsync<dynamic>(tagRequest);
    }
}
```

### Field Management

Manage custom fields in your Bento account:

```csharp
public class FieldExample
{
    private readonly IBentoFieldService _fieldService;

    public FieldExample(IBentoFieldService fieldService)
    {
        _fieldService = fieldService;
    }

    public async Task FieldExamples()
    {
        // Get all fields
        var getFieldsResponse = await _fieldService.GetFieldsAsync<dynamic>();

        // Create a new field
        var fieldRequest = new FieldRequest("custom_field");
        var createFieldResponse = await _fieldService.CreateFieldAsync<dynamic>(fieldRequest);
    }
}
```

### Email Management

> [!TIP] > **Recommended Approach**: Instead of sending emails directly via API, consider using **Events + Flows** for better email management. This approach allows you to:
>
> -   Use visual email templates created in Bento's editor
> -   Set up automatic triggers and delays
> -   Add tags and track subscriber behavior
> -   Implement rate limiting and delivery optimization
> -   Get detailed analytics and reports
>
> See the [Building the Flow guide](https://bentonow.com/docs/deliverability/double_optin#building-the-flow) and [Event-Triggered Email Example](#event-triggered-email-with-flows) below for the recommended pattern.

#### Direct Email Sending (API)

Send transactional emails directly through Bento API (requires full HTML content):

```csharp
public class EmailExample
{
    private readonly IBentoEmailService _emailService;

    public EmailExample(IBentoEmailService emailService)
    {
        _emailService = emailService;
    }

    public async Task EmailExamples()
    {
        var emailRequest = new EmailRequest(
            From: "sender@example.com",
            Subject: "Welcome to Our App",
            HtmlBody: "<p>Welcome aboard!</p>",
            To: "recipient@example.com"
        );

        var response = await _emailService.SendEmailAsync<dynamic>(emailRequest);
    }
}
```

#### Event-Triggered Email with Flows (Recommended)

For beautiful templated emails, use Events to trigger Flows with pre-designed email templates:

```csharp
public class AuthCodeEmailExample
{
    private readonly IBentoEventService _eventService;
    private readonly IBentoSubscriberService _subscriberService;

    public AuthCodeEmailExample(IBentoEventService eventService, IBentoSubscriberService subscriberService)
    {
        _eventService = eventService;
        _subscriberService = subscriberService;
    }

    public async Task SendAuthCodeEmail(string userEmail, string authCode)
    {
        // Step 1: Ensure subscriber exists
        var subscriberRequest = new SubscriberRequest(
            Email: userEmail,
            Tags: new[] { "auth_user" }
        );
        await _subscriberService.CreateSubscriberAsync<dynamic>(subscriberRequest);

        // Step 2: Trigger event that will activate your Flow
        // The Flow should be configured in Bento with:
        // - Trigger: "auth_code_requested" event
        // - Action: Send email template with {{auth_code}} placeholder
        // - Tags: Add "auth_pending" tag
        // - Rate limiting: Max 3 emails per hour per subscriber
        var eventRequest = new EventRequest(
            Type: "auth_code_requested",
            Email: userEmail,
            Details: new Dictionary<string, object>
            {
                { "auth_code", authCode },
                { "expires_at", DateTime.UtcNow.AddMinutes(15).ToString("yyyy-MM-ddTHH:mm:ssZ") },
                { "request_ip", "127.0.0.1" } // Optional: for security tracking
            }
        );

        var response = await _eventService.TrackEventAsync<dynamic>(eventRequest);

        // The beautiful email with your custom template will be sent automatically via Flow!
    }

    public async Task HandleSuccessfulAuth(string userEmail)
    {
        // Trigger event when auth is successful to remove pending tag and add completion tracking
        // NOTE: Alternatively, you can set up click tracking in your Flow
        // to automatically handle successful auth when user clicks the auth link in email
        var eventRequest = new EventRequest(
            Type: "auth_completed",
            Email: userEmail,
            Details: new Dictionary<string, object>
            {
                { "completed_at", DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ") }
            }
        );

        await _eventService.TrackEventAsync<dynamic>(eventRequest);
    }
}
```

> [!NOTE] > **Setting up the Flow in Bento:**
>
> 1. Go to Flows in your Bento dashboard
> 2. Create a new Flow with trigger "Event: auth_code_requested"
> 3. Add email action using your designed template
> 4. Use `{{auth_code}}` and other event details as personalization variables
> 5. Configure rate limiting and delivery settings
> 6. Set up completion tracking for better analytics
> 7. **Optional**: Configure click tracking in the Flow to automatically handle successful auth when user clicks the auth link, eliminating the need for `HandleSuccessfulAuth` method
>
> Learn more: [Flows Documentation](https://bentonow.com/docs/concepts/workflows)

### Broadcast Management

Manage email broadcasts:

```csharp
public class BroadcastExample
{
    private readonly IBentoBroadcastService _broadcastService;

    public BroadcastExample(IBentoBroadcastService broadcastService)
    {
        _broadcastService = broadcastService;
    }

    public async Task BroadcastExamples()
    {
        // Get all broadcasts
        var getBroadcastsResponse = await _broadcastService.GetBroadcastsAsync<dynamic>();

        // Create a new broadcast
        var broadcastRequest = new BroadcastRequest(
            Name: "Monthly Newsletter",
            Subject: "Your Monthly Update",
            Content: "<p>Hello {{ visitor.first_name }}</p>",
            Type: "plain",
            From: new ContactInfo(
                EmailAddress: "newsletter@example.com",
                Name: "Company Newsletter"
            ),
            InclusiveTags: "newsletter,active",
            BatchSizePerHour: 1000
        );

        var createResponse = await _broadcastService.CreateBroadcastAsync<dynamic>(broadcastRequest);
    }
}
```

### Stats Management

Get statistics from your Bento account:

```csharp
public class StatsExample
{
    private readonly IBentoStatsService _statsService;

    public StatsExample(IBentoStatsService statsService)
    {
        _statsService = statsService;
    }

    public async Task StatsExamples()
    {
        // Get site stats (SiteUuid defaults to the configured site)
        var siteStats = await _statsService.GetSiteStatsAsync(new SiteStatsRequest());

        // Get segment stats
        var segmentStats = await _statsService.GetSegmentStatsAsync(new SegmentStatsRequest { SegmentId = "segment_id" });

        // Get report stats
        var reportStats = await _statsService.GetReportStatsAsync(new ReportStatsRequest { ReportId = "report_id" });

        // Signups, customers and revenue by source over the last week
        var adsStats = await _statsService.GetAdsStatsAsync(new AdsStatsRequest { Dimension = AdsStatsDimensions.Source, StartDate = "last week" });
    }
}
```

### Command Management

Execute commands on subscribers:

```csharp
public class CommandExample
{
    private readonly IBentoCommandService _commandService;

    public CommandExample(IBentoCommandService commandService)
    {
        _commandService = commandService;
    }

    public async Task CommandExamples()
    {
        var commandRequest = new CommandRequest(
            Command: "add_tag",
            Email: "user@example.com",
            Query: "new_tag"
        );

        var response = await _commandService.ExecuteCommandAsync<dynamic>(commandRequest);
    }
}
```

### Experimental Features

Bento provides several experimental features:

```csharp
public class ExperimentalExample
{
    private readonly IBentoBlacklistService _blacklistService;
    private readonly IBentoValidationService _validationService;
    private readonly IBentoModerationService _moderationService;
    private readonly IBentoGenderService _genderService;

    public ExperimentalExample(
        IBentoBlacklistService blacklistService,
        IBentoValidationService validationService,
        IBentoModerationService moderationService,
        IBentoGenderService genderService)
    {
        _blacklistService = blacklistService;
        _validationService = validationService;
        _moderationService = moderationService;
        _genderService = genderService;
    }

    public async Task ExperimentalExamples()
    {
        // Check blacklist status
        var blacklistResponse = await _blacklistService.GetBlacklistStatusAsync<dynamic>(
            new BlacklistStatusRequest(Domain: "example.com")
        );

        // Validate email
        var validationResponse = await _validationService.ValidateEmailAsync<dynamic>(
            new EmailValidationRequest(EmailAddress: "test@example.com")
        );

        // Content moderation
        var moderationResponse = await _moderationService.ModerateContentAsync<dynamic>(
            new ContentModerationRequest("Content to moderate")
        );

        // Gender prediction
        var genderResponse = await _genderService.PredictGenderAsync<dynamic>(
            new GenderRequest("John Doe")
        );

        // IBentoGeolocationService is obsolete: Bento turned GeoIP lookup off and always answers {}.
    }
}
```

## Examples

For complete working examples of all features, check out the `Bento.Examples` project in the solution. This project provides a comprehensive demonstration of all SDK capabilities and serves as a reference implementation.

To run the examples:

1. Clone the repository
2. Add your Bento credentials to `Bento.Examples/appsettings.json`
3. Run the example project:

```bash
cd Bento.Examples
dotnet run
```

## Things to Know

1. **Installation**: The SDK is available via NuGet for easy installation and updates
2. The SDK uses .NET's HttpClient factory pattern for optimal performance
3. Generic methods return a `BentoResponse<T>`; typed methods return models and throw `BentoException` on failure
4. The SDK supports .NET's dependency injection for easy integration
5. All services are interface-based for easy testing and mocking
6. The SDK supports asynchronous operations throughout
7. For more advanced usage, refer to the [Bento API Documentation](https://bentonow.com/docs/api/reference)
8. Unit tests (`Bento.Tests`) run the real client against a fake HTTP handler: `dotnet test Bento.Tests`

## Contributing

We welcome contributions! Please feel free to submit pull requests, report issues, and suggest improvements.

## License

The Bento SDK for .NET is available as open source under the terms of the MIT License.
