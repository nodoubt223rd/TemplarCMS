using System.Text.Json.Serialization;
using TemplarCMS.Application.Content;
using TemplarCMS.Domain.Content;
using Microsoft.AspNetCore.Http.HttpResults;
using TemplarCMS.Api.Content;
using TemplarCMS.Api.PublicSite;
using TemplarCMS.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace TemplarCMS.Api;

public static class ApiRootEndpoints
{
    public static IEndpointRouteBuilder MapApiRootEndpoints(
        this IEndpointRouteBuilder endpoints,
        bool openApiEnabled)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        endpoints.MapGet(
            "/",
            GetLandingPageAsync)
            .WithName("GetSampleHomePage")
            .AllowAnonymous()
            .WithTags("Public site")
            .ExcludeFromDescription();

        endpoints.MapGet(
            "/{**contentPath}",
            GetContentPageAsync)
            .WithName("GetPublicContentPage")
            .AllowAnonymous()
            .WithTags("Public site")
            .ExcludeFromDescription();

        endpoints.MapGet(
                "/api/v1",
                async (HttpContext http, [FromServices] IAuthorizationService authorization) =>
                {
                    var authoring = await authorization.AuthorizeAsync(http.User, http, ApiAuthorizationPolicies.AuthorContent);
                    var reading = await authorization.AuthorizeAsync(http.User, http, ApiAuthorizationPolicies.ReadContent);
                    return await GetAsync(openApiEnabled, authoring.Succeeded, reading.Succeeded);
                })
            .WithName("GetApiRoot")
            .AllowAnonymous()
            .WithTags("Discovery")
            .Produces<ApiRootResponse>(StatusCodes.Status200OK);

        return endpoints;
    }

    public static async Task<IResult> GetLandingPageAsync(
        IContentItemService contentItemService,
        CancellationToken cancellationToken)
    {
        var home =
            await contentItemService.GetItemAsync(
                SystemSeedContentIds.Home,
                new FieldValueResolutionContext(
                    new ContentLanguage("en"),
                    ContentVersion.First),
                cancellationToken);

        if (home == null)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Sample content is initializing",
                detail: "The TemplarCMS starter content is not available yet.");
        }

        var navigationItems =
            await GetNavigationItemsAsync(
                home,
                contentItemService,
                cancellationToken);

        return PublicSitePageRenderer.RenderContentPage(
            home,
            "TemplarCMS sample site",
            navigationItems,
            home.Path);
    }

    public static async Task<IResult> GetContentPageAsync(
        string? contentPath,
        IContentItemService contentItemService,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(contentPath))
        {
            return TypedResults.NotFound();
        }

        var home =
            await contentItemService.GetItemAsync(
                SystemSeedContentIds.Home,
                new FieldValueResolutionContext(
                    new ContentLanguage("en"),
                    ContentVersion.First),
                cancellationToken);

        if (home == null)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Sample content is initializing",
                detail: "The TemplarCMS starter content is not available yet.");
        }

        var item =
            await contentItemService.GetItemAsync(
                new ContentPath($"{home.Path.Value}/{contentPath}"),
                new FieldValueResolutionContext(
                    new ContentLanguage("en"),
                    ContentVersion.First),
                cancellationToken);

        if (item == null)
        {
            return PublicSitePageRenderer.RenderNotFoundPage();
        }

        var navigationItems =
            await GetNavigationItemsAsync(
                home,
                contentItemService,
                cancellationToken);

        return PublicSitePageRenderer.RenderContentPage(
            item,
            "TemplarCMS",
            navigationItems,
            home.Path);
    }

    private static async Task<IReadOnlyCollection<ResolvedContentItem>> GetNavigationItemsAsync(
        ResolvedContentItem? home,
        IContentItemService contentItemService,
        CancellationToken cancellationToken)
    {
        if (home == null)
        {
            return Array.Empty<ResolvedContentItem>();
        }

        return await contentItemService.GetChildItemsAsync(
            home.Item.Id,
            new FieldValueResolutionContext(
                new ContentLanguage("en"),
                ContentVersion.First),
            cancellationToken);
    }

    public static Task<Ok<ApiRootResponse>> GetAsync(bool openApiEnabled, bool canAuthor, bool canRead)
    {
        return Task.FromResult(
            TypedResults.Ok(
                new ApiRootResponse
                {
                    Name = "TemplarCMS API",
                    Version = "v1",
                    Links = new ApiRootLinksResponse
                    {
                        Self = new LinkResponse
                        {
                            Href = "/api/v1"
                        },
                        Templates = canAuthor ? new LinkResponse
                        {
                            Href = "/api/v1/templates"
                        } : null,
                        FieldTypes = canAuthor ? new LinkResponse
                        {
                            Href = "/api/v1/field-types"
                        } : null,
                        ContentRoot = canAuthor ? new LinkResponse
                        {
                            Href = "/api/v1/content/root/branch?lang=en&version=1"
                        } : null,
                        ContentRootChildren = canRead ? new LinkResponse
                        {
                            Href = "/api/v1/content/root/children?lang=en&version=1"
                        } : null,
                        CreateTemplate = canAuthor ? new LinkResponse
                        {
                            Href = "/api/v1/templates"
                        } : null,
                        CreateContent = canAuthor ? new LinkResponse
                        {
                            Href = "/api/v1/content"
                        } : null,
                        OpenApi = canAuthor && openApiEnabled
                            ? new LinkResponse
                            {
                                Href = "/openapi/v1.json"
                            }
                            : null
                    }
                }));
    }
}

public sealed class ApiRootResponse
{
    public required string Name { get; init; }

    public required string Version { get; init; }

    [JsonPropertyName("_links")]
    public required ApiRootLinksResponse Links { get; init; }
}

public sealed class ApiRootLinksResponse
{
    public required LinkResponse Self { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public LinkResponse? Templates { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public LinkResponse? FieldTypes { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public LinkResponse? ContentRoot { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public LinkResponse? ContentRootChildren { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public LinkResponse? CreateTemplate { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public LinkResponse? CreateContent { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public LinkResponse? OpenApi { get; init; }
}
