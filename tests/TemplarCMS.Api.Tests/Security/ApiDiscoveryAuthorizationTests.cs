using System.Net;
using System.Text.Json;
using TemplarCMS.Api.Tests.Support;
using Xunit;

namespace TemplarCMS.Api.Tests.Security;

public sealed class ApiDiscoveryAuthorizationTests
{
    [Theory]
    [InlineData("anonymous", false, false)]
    [InlineData("invalid-key", false, false)]
    [InlineData("delivery", false, true)]
    [InlineData("restricted", false, false)]
    [InlineData("restricted-with-key", false, true)]
    [InlineData("admin", true, true)]
    [InlineData("admin-with-key", true, true)]
    [InlineData("admin-with-invalid-key", true, true)]
    public async Task DiscoveryOnlyAdvertisesLinksTheCurrentCredentialsCanUse(string credential, bool canAuthor, bool canRead)
    {
        var ct = TestContext.Current.CancellationToken;
        await using var factory = new DeliveryApiFactory();
        using var client = credential.StartsWith("admin", StringComparison.Ordinal)
            ? await factory.CreateAdminClientAsync(true, ct)
            : credential.StartsWith("restricted", StringComparison.Ordinal)
                ? await factory.CreateAdminClientAsync(false, ct)
                : factory.CreateAnonymousClient();
        if (credential == "delivery" || credential.EndsWith("-with-key", StringComparison.Ordinal))
            DeliveryAuthorizationTests.SetKey(client, factory.SiteKey.Key);
        else if (credential.Contains("invalid-key", StringComparison.Ordinal))
            DeliveryAuthorizationTests.SetKey(client, "invalid");

        using var response = await client.GetAsync("/api/v1", ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        Assert.True(response.Headers.CacheControl?.Private);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        var root = document.RootElement;
        Assert.Equal("TemplarCMS API", root.GetProperty("name").GetString());
        Assert.Equal("v1", root.GetProperty("version").GetString());
        var links = root.GetProperty("_links");
        Assert.Equal("/api/v1", links.GetProperty("self").GetProperty("href").GetString());
        Assert.Equal(canRead, links.TryGetProperty("contentRootChildren", out _));
        foreach (var name in new[] { "templates", "fieldTypes", "contentRoot", "createTemplate", "createContent", "openApi" })
            Assert.Equal(canAuthor, links.TryGetProperty(name, out _));
        Assert.Equal(canAuthor ? 8 : canRead ? 2 : 1, links.EnumerateObject().Count());

        foreach (var link in links.EnumerateObject().Where(link => link.Name is not "createTemplate" and not "createContent"))
        {
            using var target = await client.GetAsync(link.Value.GetProperty("href").GetString(), ct);
            Assert.Equal(HttpStatusCode.OK, target.StatusCode);
        }
    }
}
