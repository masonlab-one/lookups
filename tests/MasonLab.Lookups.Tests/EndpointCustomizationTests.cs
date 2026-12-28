using System.Net;
using System.Text.Json.Nodes;
using MasonLab.Lookups.AspNetCore;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace MasonLab.Lookups.Tests;

/// <summary>What an app adds around the endpoints: its own error codes, filters, metadata and keyed types.</summary>
public sealed class EndpointCustomizationTests : IAsyncLifetime
{
    private WebApplication? _app;
    private HttpClient? _client;

    private HttpClient Client => _client!;

    public async ValueTask InitializeAsync()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
        {
            if (context.ProblemDetails.Extensions.TryGetValue("code", out var code) && code is "UnknownKey")
            {
                context.ProblemDetails.Extensions["code"] = "Lookups.NotFound";
            }
        });
        builder.Services.AddOpenApi(options => options.AddLookupKeys().AddLookupKeys<SavedFilter>("setKey"));
        builder.Services.AddLookups().AddEnum<Colour>("colour");
        _app = builder.Build();
        _app.MapOpenApi();
        _app.MapGet("/saved-filter", () => new SavedFilter("colour", "Red"));
        _app.MapLookups("api/lookups")
            .AddEndpointFilter(async (context, next) =>
            {
                context.HttpContext.Response.Headers["X-Filtered"] = "yes";
                return await next(context);
            })
            .ProducesProblem(StatusCodes.Status401Unauthorized);
        await _app.StartAsync(TestContext.Current.CancellationToken);
        _client = _app.GetTestClient();
    }

    public async ValueTask DisposeAsync()
    {
        _client?.Dispose();
        if (_app is not null)
        {
            await _app.DisposeAsync();
        }
    }

    private async Task<(HttpResponseMessage Response, JsonNode Body)> GetAsync(string path)
    {
        var response = await Client.GetAsync(new Uri(path, UriKind.Relative), TestContext.Current.CancellationToken);
        var body = JsonNode.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))!;
        return (response, body);
    }

    [Fact]
    public async Task An_app_maps_the_error_codes_to_its_own()
    {
        var (response, problem) = await GetAsync("/api/lookups/size");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("Lookups.NotFound", problem["code"]!.GetValue<string>());
    }

    [Fact]
    public async Task Endpoint_filters_on_the_group_run_for_every_lookup_request()
    {
        var (response, _) = await GetAsync("/api/lookups/colour");

        Assert.Equal("yes", response.Headers.GetValues("X-Filtered").Single());
    }

    [Fact]
    public async Task The_document_shows_the_group_metadata_and_keys_on_an_app_type()
    {
        var (_, document) = await GetAsync("/openapi/v1.json");

        var responses = document["paths"]!["/api/lookups/{keys}"]!["get"]!["responses"]!.AsObject();
        Assert.True(responses.ContainsKey("401"));
        var setKey = document["components"]!["schemas"]!["SavedFilter"]!["properties"]!["setKey"]!;
        Assert.Equal(["colour"], setKey["enum"]!.AsArray().Select(value => value!.GetValue<string>()));
        var other = document["components"]!["schemas"]!["SavedFilter"]!["properties"]!["value"]!;
        Assert.Null(other["enum"]);
    }
}
