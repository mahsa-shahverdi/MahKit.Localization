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
    // Configuration section containing the supported cultures.
    private const string Section = "Localization:Cultures";

    /// <summary>
    /// It verifies that the `AddMahKitLocalization` method, 
    /// when called without providing settings, 
    /// adds the required services to the DI container using default values.
    /// </summary>
    /// [Fact] tells xUnit that this method is a test and has no input parameters.
    [Fact]
    public void Add_WithDefaults_ConfiguresDefaultCultures()
    {
        var services = new ServiceCollection();

        var result = services.AddMahKitLocalization();

        //Assert.Same: Checks for reference equality.
        Assert.Same(services, result);

        //Assert.Contains: checks that at least one member exists that matches the condition.
        Assert.Contains(services, d => d.ServiceType == typeof(IStringLocalizerFactory));

        AssertCultures(services, "en-US", "fa-IR");
    }

    /// <summary>
    /// It verifies that when the `AddMahKitLocalization` method receives 
    /// a custom `IConfiguration`, it configures the cultures defined therein 
    /// in the same order.
    /// </summary>
    [Fact]
    public void Add_WithConfiguration_UsesConfiguredCulturesInOrder()
    {
        var services = new ServiceCollection();

        services.AddMahKitLocalization(CreateConfiguration("fa-IR", "de-DE"), Section);

        AssertCultures(services, "fa-IR", "de-DE");
    }

    /// <summary>
    /// Verifies that the `AddMahKitLocalization` method 
    /// correctly throws an `ArgumentNullException` 
    /// when passed a `null` argument.
    /// </summary>
    [Fact]
    public void Add_WithNullArguments_Throws()
    {
        var services = new ServiceCollection();
        var configuration = CreateConfiguration("en-US");
        IServiceCollection nullServices = null!;

        //Assert.Throws checks the exact type of the expected exception.
        Assert.Throws<ArgumentNullException>(nullServices.AddMahKitLocalization);

        Assert.Throws<ArgumentNullException>(() => 
            nullServices.AddMahKitLocalization(configuration, Section));

        Assert.Throws<ArgumentNullException>(() => 
            services.AddMahKitLocalization(null!, Section));
    }

    /// <summary>
    /// Verifies that the `AddMahKitLocalization` method 
    /// throws an appropriate exception if it receives 
    /// an invalid section name—that is, `null`, an empty string, or 
    /// a string consisting solely of whitespace.
    /// </summary>
    /// We have used [Theory] to examine the test scenario with three different inputs.
    /// These attributes tell xUnit to execute the test method three times with different inputs.
    [Theory]
    [InlineData(null)]
    [InlineData("")] //empty string
    [InlineData("   ")] //whitespace string
    public void Add_WithInvalidSectionName_Throws(string? sectionName)
    {
        var services = new ServiceCollection();

        //`Assert.ThrowsAny` allows the expected exception—or any class derived from it—to be thrown.
        //In other words, we expect an `ArgumentException`—or one of its derived classes—to be thrown.
        var exception = Assert.ThrowsAny<ArgumentException>(
            () => services.AddMahKitLocalization(CreateConfiguration("en-US"), sectionName!));

        //Assert.Equal: Checks for value equality.
        Assert.Equal("sectionName", exception.ParamName);
    }

    /// <summary>
    /// It examines how the `AddMahKitLocalization` method behaves if 
    /// the specified section is missing from the configuration.
    /// </summary>
    [Fact]
    public void Add_WithMissingSection_Throws()
    {
        var services = new ServiceCollection();

        var exception = Assert.Throws<ArgumentException>(
            () => services.AddMahKitLocalization(CreateConfiguration(), Section));

        //This line checks that the exception message contains the name of the target section.
        Assert.Contains($"({Section})", exception.Message);

        //The test ensures that no new service is registered in this scenario.
        Assert.Empty(services);
    }

    /// <summary>
    /// Unlike the previous test, this time a Section is present, 
    /// but one of the values ​​within it is invalid.
    /// </summary>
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

    /// <summary>
    /// It verifies that the `AddMahKitLocalization` method throws an `ArgumentException` 
    /// if the culture name specified in the configuration is invalid 
    /// or unrecognized by .NET.
    /// </summary>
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

    /// <summary>
    /// Verifies that if the `UseMahKitLocalization` method is called 
    /// on an `IApplicationBuilder` with a `null` value, 
    /// it correctly throws an `ArgumentNullException`.
    /// </summary>
    [Fact]
    public void Use_WithNullApp_Throws()
    {
        IApplicationBuilder app = null!;

        Assert.Throws<ArgumentNullException>(app.UseMahKitLocalization);
    }

    /// <summary>
    /// We want to ensure that when an HTTP request is received, 
    /// the application's current culture (`CurrentCulture`) and 
    /// user interface culture (`CurrentUICulture`) 
    /// are set based on the language of the request.
    /// </summary>
    [Theory]
    [InlineData("fa-IR", "fa-IR")]
    [InlineData("en-US", "en-US")]
    [InlineData("de-DE", "en-US")] //Request with an unsupported culture
    public async Task Use_SetsRequestCulture(string requested, string expected)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddMahKitLocalization();
        using var provider = services.BuildServiceProvider();

        //Their initial value is null because
        //the request has not yet been executed, and we do not have a value to store.
        string? culture = null;
        string? uiCulture = null;

        //`ApplicationBuilder` It is used to build the pipeline or
        //chain of ASP.NET Core middleware.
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

    /// <summary>
    /// This method creates an in-memory `IConfiguration` and 
    /// assigns the input cultures as values ​​within a section of 
    /// the application configuration.
    /// </summary>
    private static IConfiguration CreateConfiguration(params string[] cultures)
    {
        //AddInMemoryCollection accepts a collection of key-value pairs and registers them as a configuration source in memory.
        return new ConfigurationBuilder()
            .AddInMemoryCollection(cultures.Select((culture, index) =>
                new KeyValuePair<string, string?>($"{Section}:{index}", culture)))
            .Build();
    }

    /// <summary>
    /// The objective is to verify that `AddMahKitLocalization` has correctly registered 
    /// the settings related to `RequestLocalizationOptions` in the DI container.
    /// </summary>
    /// <param name="services">The set of services whose settings we intend to review</param>
    /// <param name="expected">An array of cultures that we expect to have been recorded.</param>
    /// <!-- static: We do not need to create an instance of the test class to call this method. -->
    private static void AssertCultures(IServiceCollection services, params string[] expected)
    {
        //`BuildServiceProvider` creates a Service Provider based on the existing registrations.
        //Using `using var` ensures that the `provider` is automatically disposed of at the end of the method.
        using var provider = services.BuildServiceProvider();

        var options = provider
            .GetRequiredService<IOptions<RequestLocalizationOptions>>().Value;

        //If the input array is this: "en-US", "fa-IR" ---> options.DefaultRequestCulture.Culture.Name == "en-US"
        Assert.Equal(expected[0], options.DefaultRequestCulture.Culture.Name);

        // SupportedCultures: Defines cultures used for formatting dates, numbers, and currencies. 
        Assert.Equal(expected, options.SupportedCultures!.Select(c => c.Name));

        // SupportedUICultures: Defines cultures used for selecting localized UI resources and translations.
        Assert.Equal(expected, options.SupportedUICultures!.Select(c => c.Name));
    }
}