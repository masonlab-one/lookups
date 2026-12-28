using System.Net;
using System.Net.Http.Headers;
using System.Text.Json.Nodes;
using MasonLab.Lookups.AspNetCore;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace MasonLab.Lookups.Tests;

public sealed class EndpointTests : IAsyncLifetime
{
    private WebApplication? _app;
    private HttpClient? _client;

    private HttpClient Client => _client!;

    public async ValueTask InitializeAsync()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddHybridCache();
        builder.Services.AddOpenApi(options => options.AddLookupKeys());
        builder.Services.AddLookups()
            .AddEnum<Colour>("colour")
            .AddEnum<FileKind>("fileKind")
            .AddScopedProvider<TeamProvider>()
            .AddScope(services => services.GetRequiredService<Microsoft.AspNetCore.Http.IHttpContextAccessor>()
                .HttpContext?.Request.Headers["X-Org"].FirstOrDefault());
        builder.Services.AddHttpContextAccessor();
        _app = builder.Build();
        _app.MapOpenApi();
        _app.MapLookups("api/lookups");
        _app.MapScopedLookups("api/organization-lookups");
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

    private Task<HttpResponseMessage> GetAsync(string path, Action<HttpRequestHeaders>? headers = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, new Uri(path, UriKind.Relative));
        headers?.Invoke(request.Headers);
        return Client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    private static async Task<JsonNode> JsonAsync(HttpResponseMessage response) =>
        JsonNode.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))!;

    [Fact]
    public async Task The_catalogue_comes_with_an_etag_and_camel_case_json()
    {
        using var response = await GetAsync("/api/lookups");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(response.Headers.ETag);
        Assert.False(response.Headers.ETag!.IsWeak);
        var cache = response.Headers.CacheControl!;
        Assert.True(cache.Private && cache.MustRevalidate && cache.MaxAge == TimeSpan.Zero);
        var body = await JsonAsync(response);
        Assert.Equal(response.Headers.ETag.Tag, body["eTag"]!.GetValue<string>());
        Assert.Equal("colour", body["sets"]![0]!["key"]!.GetValue<string>());
        Assert.Equal("Green", body["sets"]![0]!["entries"]![0]!["name"]!.GetValue<string>());
        Assert.Null(body["sets"]![0]!["entries"]![0]!["attributes"]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_client_holding_the_version_gets_304(bool weak)
    {
        using var first = await GetAsync("/api/lookups/colour");
        var tag = first.Headers.ETag!.Tag;

        using var second = await GetAsync("/api/lookups/colour", headers =>
            headers.IfNoneMatch.Add(new EntityTagHeaderValue(tag, weak)));

        Assert.Equal(HttpStatusCode.NotModified, second.StatusCode);
    }

    [Fact]
    public async Task An_etag_held_for_other_sets_never_confirms_these()
    {
        using var whole = await GetAsync("/api/lookups");
        using var fileKind = await GetAsync("/api/lookups/fileKind");

        using var colour = await GetAsync("/api/lookups/colour", headers =>
        {
            headers.IfNoneMatch.Add(whole.Headers.ETag!);
            headers.IfNoneMatch.Add(fileKind.Headers.ETag!);
        });

        Assert.Equal(HttpStatusCode.OK, colour.StatusCode);
        Assert.Equal("colour", (await JsonAsync(colour))["sets"]![0]!["key"]!.GetValue<string>());
    }

    [Fact]
    public async Task Sets_by_key_come_in_the_order_asked()
    {
        using var response = await GetAsync("/api/lookups/fileKind,colour");

        var body = await JsonAsync(response);
        Assert.Equal(["fileKind", "colour"], body["sets"]!.AsArray().Select(set => set!["key"]!.GetValue<string>()));
    }

    [Fact]
    public async Task An_unknown_key_is_a_404_problem()
    {
        using var response = await GetAsync("/api/lookups/colour,size");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
        var problem = await JsonAsync(response);
        Assert.Equal("UnknownKey", problem["code"]!.GetValue<string>());
        Assert.Contains("size", problem["detail"]!.GetValue<string>(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_malformed_key_is_a_400_problem()
    {
        using var response = await GetAsync("/api/lookups/1colour");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("MalformedKey", (await JsonAsync(response))["code"]!.GetValue<string>());
    }

    [Fact]
    public async Task Scoped_sets_need_a_scope()
    {
        using var refused = await GetAsync("/api/organization-lookups/team");
        using var served = await GetAsync("/api/organization-lookups/team", headers => headers.Add("X-Org", "org-7"));

        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
        Assert.Equal(HttpStatusCode.OK, served.StatusCode);
        Assert.NotNull(served.Headers.ETag);
        Assert.Equal("team-org-7", (await JsonAsync(served))["sets"]![0]!["entries"]![0]!["name"]!.GetValue<string>());
    }

    [Fact]
    public async Task The_openapi_document_lists_every_key()
    {
        using var response = await GetAsync("/openapi/v1.json");

        var document = await JsonAsync(response);
        var key = document["components"]!["schemas"]!["LookupSet"]!["properties"]!["key"]!;
        Assert.Equal("string", key["type"]!.GetValue<string>());
        Assert.Equal(["colour", "fileKind", "ledger", "team"], key["enum"]!.AsArray().Select(value => value!.GetValue<string>()));
        Assert.NotNull(document["paths"]!["/api/lookups/{keys}"]);
    }
}
