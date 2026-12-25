using System.Globalization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using Xunit;

namespace MahKit.Localization.Tests;

public class LocalizationServiceCollectionExtensionsTests
{
    private const string Section = "Localization:Cultures";

    [Fact]
    public void Add_WithDefaults_ConfiguresDefaultCultures()
    {
        var services = new ServiceCollection();

        var result = services.AddMahKitLocalization();

        Assert.Same(services, result);
        Assert.Contains(services, d => d.ServiceType == typeof(IStringLocalizerFactory));
        AssertCultures(services, "en-US", "fa-IR");
    }

    [Fact]
    public void Add_WithConfiguration_UsesConfiguredCulturesInOrder()
    {
        var services = new ServiceCollection();

        services.AddMahKitLocalization(CreateConfiguration("fa-IR", "de-DE"), Section);

        AssertCultures(services, "fa-IR", "de-DE");
    }

    [Fact]
    public void Add_WithNullArguments_Throws()
    {
        var services = new ServiceCollection();
        var configuration = CreateConfiguration("en-US");
        IServiceCollection nullServices = null!;

        Assert.Throws<ArgumentNullException>(() => nullServices.AddMahKitLocalization());
        Assert.Throws<ArgumentNullException>(
            () => nullServices.AddMahKitLocalization(configuration, Section));
        Assert.Throws<ArgumentNullException>(
            () => services.AddMahKitLocalization(null!, Section));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Add_WithInvalidSectionName_Throws(string? sectionName)
    {
        var services = new ServiceCollection();

        var exception = Assert.ThrowsAny<ArgumentException>(
            () => services.AddMahKitLocalization(CreateConfiguration("en-US"), sectionName!));

        Assert.Equal("sectionName", exception.ParamName);
    }

    [Fact]
    public void Add_WithMissingSection_Throws()
    {
        var services = new ServiceCollection();

        var exception = Assert.Throws<ArgumentException>(
            () => services.AddMahKitLocalization(CreateConfiguration(), Section));

        Assert.Contains($"({Section})", exception.Message);
        Assert.Empty(services);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Add_WithBlankCulture_Throws(string culture)
    {
        var services = new ServiceCollection();

        Assert.Throws<ArgumentException>(
            () => services.AddMahKitLocalization(
                CreateConfiguration("en-US", culture), Section));
        Assert.Empty(services);
    }

    [Theory]
    [InlineData("!invalid!")]
    [InlineData("xx-YY")]
    public void Add_WithUnknownCulture_Throws(string culture)
    {
        var services = new ServiceCollection();

        var exception = Assert.Throws<ArgumentException>(
            () => services.AddMahKitLocalization(
                CreateConfiguration("en-US", culture), Section));

        Assert.Contains($"({culture})", exception.Message);
        Assert.Empty(services);
    }

    [Fact]
    public void Use_WithNullApp_Throws()
    {
        IApplicationBuilder app = null!;

        Assert.Throws<ArgumentNullException>(() => app.UseMahKitLocalization());
    }

    [Theory]
    [InlineData("fa-IR", "fa-IR")]
    [InlineData("en-US", "en-US")]
    [InlineData("de-DE", "en-US")] // unsupported: falls back to default
    public async Task Use_SetsRequestCulture(string requested, string expected)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddMahKitLocalization();
        using var provider = services.BuildServiceProvider();

        string? culture = null;
        string? uiCulture = null;
        var app = new ApplicationBuilder(provider);
        app.UseMahKitLocalization();
        app.Run(_ =>
        {
            culture = CultureInfo.CurrentCulture.Name;
            uiCulture = CultureInfo.CurrentUICulture.Name;
            return Task.CompletedTask;
        });

        var context = new DefaultHttpContext { RequestServices = provider };
        context.Request.Headers.AcceptLanguage = requested;
        await app.Build()(context);

        Assert.Equal(expected, culture);
        Assert.Equal(expected, uiCulture);
    }

    private static IConfiguration CreateConfiguration(params string[] cultures) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(cultures.Select((culture, index) =>
                new KeyValuePair<string, string?>($"{Section}:{index}", culture)))
            .Build();

    private static void AssertCultures(IServiceCollection services, params string[] expected)
    {
        using var provider = services.BuildServiceProvider();
        var options = provider
            .GetRequiredService<IOptions<RequestLocalizationOptions>>().Value;

        Assert.Equal(expected[0], options.DefaultRequestCulture.Culture.Name);
        Assert.Equal(expected, options.SupportedCultures!.Select(c => c.Name));
        Assert.Equal(expected, options.SupportedUICultures!.Select(c => c.Name));
    }
}