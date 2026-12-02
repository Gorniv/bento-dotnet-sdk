using System;
using Bento.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Bento.Extensions;

public static class ServiceCollectionExtensions
{
    /// <summary>Registers the Bento client and all services, with options from the <c>Bento</c> configuration section.</summary>
    public static IServiceCollection AddBentoClient(this IServiceCollection services, IConfiguration configuration)
    {
        if (configuration == null) throw new ArgumentNullException(nameof(configuration));
        services.Configure<BentoOptions>(configuration.GetSection(BentoOptions.SectionName));
        return services.AddBentoServices();
    }

    /// <summary>Registers the Bento client and all services, with options set in code.</summary>
    public static IServiceCollection AddBentoClient(this IServiceCollection services, Action<BentoOptions> configure)
    {
        if (configure == null) throw new ArgumentNullException(nameof(configure));
        services.Configure(configure);
        return services.AddBentoServices();
    }

    private static IServiceCollection AddBentoServices(this IServiceCollection services)
    {
        services.AddHttpClient<IBentoClient, BentoClient>();

        services.AddScoped<IBentoEventService, BentoEventService>();
        services.AddScoped<IBentoSubscriberService, BentoSubscriberService>();
        services.AddScoped<IBentoExportService, BentoExportService>();
        services.AddScoped<IBentoTagService, BentoTagService>();
        services.AddScoped<IBentoFieldService, BentoFieldService>();
        services.AddScoped<IBentoEmailService, BentoEmailService>();
        services.AddScoped<IBentoBroadcastService, BentoBroadcastService>();
        services.AddScoped<IBentoStatsService, BentoStatsService>();
        services.AddScoped<IBentoCommandService, BentoCommandService>();
        services.AddScoped<IBentoDataDeletionService, BentoDataDeletionService>();
        services.AddScoped<IBentoSegmentService, BentoSegmentService>();
        services.AddScoped<IBentoSequenceService, BentoSequenceService>();
        services.AddScoped<IBentoWorkflowService, BentoWorkflowService>();
        services.AddScoped<IBentoTemplateService, BentoTemplateService>();
        services.AddScoped<IBentoUploadService, BentoUploadService>();
        services.AddScoped<IBentoFormService, BentoFormService>();
        services.AddScoped<IBentoDeliveryService, BentoDeliveryService>();
        services.AddScoped<IBentoChatService, BentoChatService>();
        services.AddScoped<IBentoPushService, BentoPushService>();
        services.AddScoped<IBentoBlacklistService, BentoBlacklistService>();
        services.AddScoped<IBentoValidationService, BentoValidationService>();
        services.AddScoped<IBentoModerationService, BentoModerationService>();
        services.AddScoped<IBentoGenderService, BentoGenderService>();
#pragma warning disable CS0618 // Legacy geolocation stays registered for old callers.
        services.AddScoped<IBentoGeolocationService, BentoGeolocationService>();
#pragma warning restore CS0618

        return services;
    }
}
