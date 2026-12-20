using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace MahKit.Localization;

public static class LocalizationServiceCollectionExtensions
{
    /// <summary>
    /// the default supported cultures: English (<c>en-US</c>) and Persian (<c>fa-IR</c>).
    /// </summary>
    private static readonly string[] DefaultSupportedCultures = ["en-US", "fa-IR"];

    /// <summary>
    /// Adds localization with the default supported cultures: English (<c>en-US</c>) and Persian (<c>fa-IR</c>).
    /// The first culture, <c>en-US</c>, is used as the default.
    /// </summary>
    public static IServiceCollection AddMahKitLocalization(this IServiceCollection services) => 
        services.AddCore(DefaultSupportedCultures);

    /// <summary>
    /// Adds localization using the cultures listed in the given configuration section.
    /// Falls back to English (<c>en-US</c>) and Persian (<c>fa-IR</c>) if the section is missing or empty.
    /// </summary>
    /// <param name="configuration">The application configuration.</param>
    /// <param name="sectionName">The section containing an array of culture names.</param>
    public static IServiceCollection AddMahKitLocalization(
        this IServiceCollection services,
        IConfiguration configuration,
        string sectionName)
    {
        var configured = configuration.GetSection(sectionName).Get<string[]>();

        return services.AddCore(configured is { Length: > 0 } 
            ? configured 
            : DefaultSupportedCultures);
    }

    /// <summary>
    /// Registers the localization services and configures request localization.
    /// </summary>
    /// <param name="services">The service collection to add the services to.</param>
    /// <param name="supportedCultures">
    /// The supported culture names, e.g. <c>["en-US", "fa-IR"]</c>.
    /// The first item is used as the default culture, so the array must not be empty.
    /// </param>
    /// <returns>The same <see cref="IServiceCollection"/> so that calls can be chained.</returns>
    private static IServiceCollection AddCore(
        this IServiceCollection services, 
        string[] supportedCultures)
    {
        services.AddLocalization();

        services.Configure<RequestLocalizationOptions>(options =>
        {
            options
                .SetDefaultCulture(supportedCultures[0])
                .AddSupportedCultures(supportedCultures)
                .AddSupportedUICultures(supportedCultures);
        });

        return services;
    }

    /// <summary>
    /// Adds the request localization middleware to the pipeline, using the cultures
    /// configured by <c>AddMahKitLocalization</c>.
    /// </summary>
    /// <remarks>
    /// Call this before any middleware or endpoint that produces localized messages,
    /// for example before <c>MapGet</c> or <c>MapControllers</c>.
    /// <c>AddMahKitLocalization</c> must be called first.
    /// </remarks>
    /// <param name="app">The application builder.</param>
    /// <returns>The same <see cref="IApplicationBuilder"/> so that calls can be chained.</returns>
    public static IApplicationBuilder UseMahKitLocalization(this IApplicationBuilder app)
    {
        var options = app.ApplicationServices
            .GetRequiredService<IOptions<RequestLocalizationOptions>>().Value;

        return app.UseRequestLocalization(options);
    }
}