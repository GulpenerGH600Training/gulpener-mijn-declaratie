using System.Net;
using System.Text.RegularExpressions;
using gulpener_mijn_declaratie.Data;
using gulpener_mijn_declaratie.Models;
using gulpener_mijn_declaratie.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace gulpener_mijn_declaratie.Tests;

public sealed class BrandIntegrationTests : IDisposable
{
    private const string Email = "brand-test@example.invalid";
    private readonly string password = $"A1!{Guid.NewGuid():N}";
    private readonly string database = Path.Combine(Path.GetTempPath(), $"brand-tests-{Guid.NewGuid():N}.db");
    private readonly WebApplicationFactory<Program> factory;

    public BrandIntegrationTests()
    {
        factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.ConfigureAppConfiguration((_, configuration) =>
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["BootstrapAdmin:Email"] = Email,
                    ["BootstrapAdmin:Password"] = password
                }));
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<ApplicationDbContext>>();
                services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite($"Data Source={database}"));
            });
        });
    }

    [Theory]
    [InlineData("centraal-beheer", "Centraal Beheer", "cb-logo-darkgreen.svg")]
    [InlineData("avero", "Avéro Achmea", "avero-logo.jfif")]
    [InlineData("interpolis", "Interpolis", "interpolis-logo.png")]
    public async Task BrandPageAndChallengeUseTheSamePrefix(string slug, string name, string logo)
    {
        using var client = CreateClient();
        var page = await client.GetAsync($"/{slug}");
        var html = WebUtility.HtmlDecode(await page.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.Contains(name, html);
        Assert.Contains($"theme-{slug}", html);
        Assert.Contains($"href=\"/{slug}/Account/Login\"", html);
        Assert.Contains($"src=\"/{slug}/images/{logo}?", html);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/{slug}/images/{logo}")).StatusCode);

        var challenge = await client.GetAsync($"/{slug}/Expenses");
        Assert.Equal(HttpStatusCode.Redirect, challenge.StatusCode);
        Assert.StartsWith($"/{slug}/Account/Login?", challenge.Headers.Location!.PathAndQuery);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/Account/Login")]
    [InlineData("/unknown")]
    [InlineData("/averox/Expenses")]
    public async Task MissingOrUnknownBrandReturnsNotFound(string path)
    {
        using var client = CreateClient();
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(path)).StatusCode);
    }

    [Fact]
    public async Task LoginSessionAndFormsWorkAcrossBrands()
    {
        using var client = CreateClient();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.Equal(database, db.Database.GetDbConnection().DataSource);
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await users.FindByEmailAsync(Email);
        Assert.NotNull(user);
        Assert.True(await users.CheckPasswordAsync(user, password));
        var loginPage = await client.GetStringAsync("/interpolis/Account/Login");
        var login = await client.PostAsync("/interpolis/Account/Login", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Email"] = Email,
                ["Password"] = password,
                ["__RequestVerificationToken"] = InputValue(loginPage, "__RequestVerificationToken")
            }));
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        Assert.Equal("/interpolis", login.Headers.Location!.OriginalString);

        foreach (var slug in new[] { "interpolis", "avero", "centraal-beheer" })
        {
            var expenses = await client.GetAsync($"/{slug}/Expenses");
            Assert.Equal(HttpStatusCode.OK, expenses.StatusCode);
            Assert.Contains($"href=\"/{slug}/Expenses/Create\"", await expenses.Content.ReadAsStringAsync());

            var admin = await client.GetStringAsync($"/{slug}/Admin/Users");
            Assert.Contains($"action=\"/{slug}/Admin/CreateUser\"", admin);
            var reset = await client.PostAsync($"/{slug}/Admin/PasswordResetLink", new FormUrlEncodedContent(
                new Dictionary<string, string>
                {
                    ["userId"] = InputValue(admin, "userId"),
                    ["__RequestVerificationToken"] = InputValue(admin, "__RequestVerificationToken")
                }));
            Assert.Equal(HttpStatusCode.OK, reset.StatusCode);
            var resetHtml = WebUtility.HtmlDecode(await reset.Content.ReadAsStringAsync());
            Assert.Contains($"/{slug}/Account/ResetPassword?", resetHtml);

            var forbidden = await client.GetAsync($"/{slug}/Expenses/Pending");
            Assert.Equal(HttpStatusCode.Redirect, forbidden.StatusCode);
            Assert.StartsWith($"/{slug}/Account/AccessDenied", forbidden.Headers.Location!.PathAndQuery);
            var deniedPage = await client.GetAsync(forbidden.Headers.Location);
            Assert.Equal(HttpStatusCode.Forbidden, deniedPage.StatusCode);
            Assert.Contains($"theme-{slug}", await deniedPage.Content.ReadAsStringAsync());
        }
    }

    [Theory]
    [InlineData("//example.com")]
    [InlineData("~/Account/Login")]
    [InlineData("/avero/Expenses")]
    [InlineData("/interpolis/../avero/Expenses")]
    public async Task LoginRejectsInvalidOrOtherBrandReturnUrls(string returnUrl)
    {
        using var client = CreateClient();
        var loginPage = await client.GetStringAsync("/interpolis/Account/Login");
        var response = await client.PostAsync("/interpolis/Account/Login", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Email"] = Email,
                ["Password"] = password,
                ["ReturnUrl"] = returnUrl,
                ["__RequestVerificationToken"] = InputValue(loginPage, "__RequestVerificationToken")
            }));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task LoginReturnsToTheRequestedPageWithinTheBrand()
    {
        using var client = CreateClient();
        var page = await client.GetStringAsync("/interpolis/Account/Login");
        var response = await client.PostAsync("/interpolis/Account/Login", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Email"] = Email,
                ["Password"] = password,
                ["ReturnUrl"] = "/interpolis/Expenses",
                ["__RequestVerificationToken"] = InputValue(page, "__RequestVerificationToken")
            }));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/interpolis/Expenses", response.Headers.Location!.OriginalString);
    }

    [Fact]
    public async Task ProductionExceptionPageRetainsBrand()
    {
        using var production = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.ConfigureServices(services =>
                services.Replace(ServiceDescriptor.Scoped<IReceiptStorage, FailingReceiptStorage>()));
        });
        using var client = production.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false,
            HandleCookies = true
        });
        var loginPage = await client.GetStringAsync("/avero/Account/Login");
        var login = await client.PostAsync("/avero/Account/Login", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["Email"] = Email,
                ["Password"] = password,
                ["__RequestVerificationToken"] = InputValue(loginPage, "__RequestVerificationToken")
            }));
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);

        var createPage = await client.GetStringAsync("/avero/Expenses/Create");
        using var form = new MultipartFormDataContent
        {
            { new StringContent(InputValue(createPage, "__RequestVerificationToken")), "__RequestVerificationToken" },
            { new StringContent("2026-01-01"), "ExpenseDate" },
            { new StringContent("10.00"), "Amount" },
            { new StringContent("Reis"), "Category" },
            { new StringContent("Trein"), "Description" },
            { new ByteArrayContent("%PDF-1.7"u8.ToArray()), "Receipt", "receipt.pdf" }
        };
        var response = await client.PostAsync("/avero/Expenses/Create", form);
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Contains("theme-avero", await response.Content.ReadAsStringAsync());
    }

    private HttpClient CreateClient() => factory.CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
        AllowAutoRedirect = false,
        HandleCookies = true
    });

    private static string InputValue(string html, string name)
    {
        var match = Regex.Match(html, $"name=\"{Regex.Escape(name)}\"[^>]*value=\"([^\"]*)\"");
        Assert.True(match.Success, $"Input '{name}' not found.");
        return WebUtility.HtmlDecode(match.Groups[1].Value);
    }

    public void Dispose()
    {
        factory.Dispose();
        SqliteConnection.ClearAllPools();
        foreach (var path in new[] { database, database + "-wal", database + "-shm" })
        {
            File.Delete(path);
        }
    }

    private sealed class FailingReceiptStorage : IReceiptStorage
    {
        public Task<string> SaveAsync(IFormFile file, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("Test failure");

        public Task<(Stream Content, string ContentType, string DownloadName)?> OpenReadAsync(
            string storedFileName, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("Test failure");
    }
}
