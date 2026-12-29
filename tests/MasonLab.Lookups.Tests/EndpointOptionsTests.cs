using System.Net;
using MasonLab.Lookups.AspNetCore;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace MasonLab.Lookups.Tests;

public sealed class EndpointOptionsTests
{
    [Fact]
    public async Task Names_and_tags_can_be_changed_so_the_endpoints_map_twice()
    {
        await using var app = await StartAsync(app =>
        {
            app.MapLookups("lookups");
            app.MapLookups("admin/lookups", options =>
            {
                options.NamePrefix = "Admin";
                options.Tags = ["Admin"];
            });
            app.MapScopedLookups("scoped-lookups", options => options.Tags = []);
        });

        var endpoints = app.Services.GetRequiredService<EndpointDataSource>().Endpoints;
        string[] Tags(string name) => [.. endpoints.Single(endpoint => Name(endpoint) == name).Metadata
            .GetOrderedMetadata<ITagsMetadata>().SelectMany(tags => tags.Tags)];

        Assert.Equal(
            ["AdminGetLookupSets", "AdminGetLookups", "GetLookupSets", "GetLookups", "GetScopedLookupSets"],
            endpoints.Select(Name).Order(StringComparer.Ordinal));
        Assert.Equal(["Lookups"], Tags("GetLookups"));
        Assert.Equal(["Admin"], Tags("AdminGetLookupSets"));
        Assert.Empty(Tags("GetScopedLookupSets"));
    }

    [Fact]
    public async Task A_refusal_goes_through_the_hook_when_one_is_set()
    {
        await using var app = await StartAsync(app =>
        {
            app.MapLookups("lookups", options => options.Refused = (_, result) =>
                Results.Json(new { error = result.Error.ToString(), keys = result.Keys }, statusCode: StatusCodes.Status422UnprocessableEntity));
            app.MapScopedLookups("scoped-lookups", options => options.Refused = (_, result) => Results.Text(result.Error.ToString(), statusCode: 418));
        });
        using var client = app.GetTestClient();
        var cancellation = TestContext.Current.CancellationToken;

        using var unknown = await client.GetAsync(new Uri("/lookups/nope", UriKind.Relative), cancellation);
        using var found = await client.GetAsync(new Uri("/lookups/colour", UriKind.Relative), cancellation);
        using var noScope = await client.GetAsync(new Uri("/scoped-lookups/team", UriKind.Relative), cancellation);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, unknown.StatusCode);
        Assert.Equal("""{"error":"UnknownKey","keys":["nope"]}""", await unknown.Content.ReadAsStringAsync(cancellation));
        Assert.Equal(HttpStatusCode.OK, found.StatusCode);
        Assert.Equal((HttpStatusCode)418, noScope.StatusCode);
        Assert.Equal("NoScope", await noScope.Content.ReadAsStringAsync(cancellation));
    }

    private static string? Name(Endpoint endpoint) => endpoint.Metadata.GetMetadata<IEndpointNameMetadata>()?.EndpointName;

    private static async Task<WebApplication> StartAsync(Action<WebApplication> map)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddLookups()
            .AddEnum<Colour>("colour")
            .AddScopedProvider<TeamProvider>()
            .AddScope(_ => null);
        var app = builder.Build();
        map(app);
        await app.StartAsync(TestContext.Current.CancellationToken);
        return app;
    }
}
