using MahKit.Localization.Resources;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.Globalization;

namespace MahKit.Localization;

/// <summary>
/// Provides extension methods for registering and configuring
/// MahKit localization services and middleware.
/// </summary>
public static class LocalizationServiceCollectionExtensions
{
    // Default cultures supported when no custom configuration is provided.
    private static readonly string[] DefaultSupportedCultures = ["en-US", "fa-IR"];

    /// <summary>
    /// Registers localization services using the default supported cultures.
    /// </summary>
    /// <param name="services">
    /// The service collection to add the localization services to.
    /// </param>
    /// <returns>
    /// The updated service collection.
    /// </returns>
    public static IServiceCollection AddMahKitLocalization(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        return services.AddCore(DefaultSupportedCultures);
    }

    /// <summary>
    /// Registers localization services using the cultures specified
    /// in the application configuration.
    /// </summary>
    /// <param name="services">
    /// The service collection to add the localization services to.
    /// </param>
    /// <param name="configuration">
    /// The application configuration containing the supported cultures.
    /// </param>
    /// <param name="sectionName">
    /// The configuration section name containing the supported cultures.
    /// </param>
    /// <returns>
    /// The updated service collection.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="services"/> or
    /// <paramref name="configuration"/> is null.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="sectionName"/> is null, empty,
    /// or consists only of white-space characters, when no cultures
    /// are configured, or when a configured culture is invalid.
    /// </exception>
    public static IServiceCollection AddMahKitLocalization(
    this IServiceCollection services,
    IConfiguration configuration,
    string sectionName)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentException.ThrowIfNullOrWhiteSpace(sectionName);

        var supportedCultures = configuration.GetSection(sectionName).Get<string[]>();

        if (supportedCultures is not { Length: > 0 })
            throw new ArgumentException(
                string.Format(Messages.AtLeastOneItemRequired, $"{Messages.CultureLabel} ({sectionName})"));

        foreach (var culture in supportedCultures)
        {
            if (string.IsNullOrWhiteSpace(culture))
                throw new ArgumentException(
                    string.Format(Messages.Required, Messages.CultureLabel));
            try
            {
                _ = CultureInfo.GetCultureInfo(culture, predefinedOnly: true);
            }
            catch (CultureNotFoundException)
            {
                throw new ArgumentException(
                    string.Format(Messages.Invalid, $"{Messages.CultureLabel} ({culture})"));
            }
        }

        return services.AddCore(supportedCultures);
    }

    /// <summary>
    /// Registers the localization services and configures the supported
    /// cultures and UI cultures.
    /// </summary>
    /// <param name="services">
    /// The service collection to add the localization services to.
    /// </param>
    /// <param name="supportedCultures">
    /// The cultures supported by the application.
    /// The first culture is used as the default culture.
    /// </param>
    /// <returns>
    /// The updated service collection.
    /// </returns>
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
    /// Adds the request localization middleware to the application pipeline.
    /// </summary>
    /// <param name="app">
    /// The application builder used to configure the middleware pipeline.
    /// </param>
    /// <returns>
    /// The application builder with the localization middleware added.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="app"/> is null.
    /// </exception>
    public static IApplicationBuilder UseMahKitLocalization(this IApplicationBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        return app.UseRequestLocalization();
    }
}