using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace MahKit.Localization;

public static class LocalizationServiceCollectionExtensions
{
    private const string DefaultSectionName = "CultureSettings:SupportedCultures";

    public static IServiceCollection AddMahKitLocalization(
    this IServiceCollection services,
    IConfiguration configuration,
    string sectionName = DefaultSectionName)
    {
        var supportedCultures = configuration.GetSection(sectionName).Get<string[]>();

        if (supportedCultures is null || supportedCultures.Length == 0)
        {
            throw new InvalidOperationException(
                $"Configuration section '{sectionName}' is missing or empty.");
        }

        services.Configure<RequestLocalizationOptions>(options =>
        {
            options
                .SetDefaultCulture(supportedCultures[0])
                .AddSupportedCultures(supportedCultures)
                .AddSupportedUICultures(supportedCultures);
        });

        return services;
    }

    public static IApplicationBuilder UseMahKitLocalization(this IApplicationBuilder app)
    {
        var options = app.ApplicationServices
            .GetRequiredService<IOptions<RequestLocalizationOptions>>().Value;

        return app.UseRequestLocalization(options);
    }
}