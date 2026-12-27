namespace MasonLab.Lookups.Tests;

public sealed class CatalogueTests
{
    private static LookupSet Set(string label, IReadOnlyDictionary<string, string>? attributes = null) =>
        new("status", [new LookupEntry("1", "Open", label, attributes)]);

    [Fact]
    public void The_etag_is_a_quoted_strong_tag_that_changes_with_a_label()
    {
        var open = LookupCatalogue.Create([Set("Open")]);
        var reworded = LookupCatalogue.Create([Set("Opened")]);

        Assert.Matches("^\"[0-9a-f]{32}\"$", open.ETag);
        Assert.Equal(open.ETag, LookupCatalogue.Create([Set("Open")]).ETag);
        Assert.NotEqual(open.ETag, reworded.ETag);
    }

    [Fact]
    public void Attribute_order_does_not_change_the_etag()
    {
        var first = new Dictionary<string, string> { ["a"] = "1", ["b"] = "2" };
        var second = new Dictionary<string, string> { ["b"] = "2", ["a"] = "1" };

        Assert.Equal(
            LookupCatalogue.Create([Set("Open", first)]).ETag,
            LookupCatalogue.Create([Set("Open", second)]).ETag);
        Assert.NotEqual(LookupCatalogue.Create([Set("Open")]).ETag, LookupCatalogue.Create([Set("Open", first)]).ETag);
    }

    [Fact]
    public void Adjacent_fields_cannot_run_together()
    {
        var split = LookupCatalogue.Create([new LookupSet("ab", [new LookupEntry("c", "d", "e")])]);
        var joined = LookupCatalogue.Create([new LookupSet("a", [new LookupEntry("bc", "d", "e")])]);

        Assert.NotEqual(split.ETag, joined.ETag);
    }

    [Fact]
    public void Find_ignores_case()
    {
        var catalogue = LookupCatalogue.Create([Set("Open")]);

        Assert.NotNull(catalogue.Find("STATUS"));
        Assert.Null(catalogue.Find("other"));
    }

    [Theory]
    [InlineData("module", true)]
    [InlineData("setting.theme", true)]
    [InlineData("a-b_c.9", true)]
    [InlineData("9lives", false)]
    [InlineData("has space", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Keys_start_with_a_letter(string? key, bool wellFormed) =>
        Assert.Equal(wellFormed, LookupKeys.IsWellFormed(key));

    [Fact]
    public void A_key_longer_than_the_limit_is_malformed() =>
        Assert.False(LookupKeys.IsWellFormed(new string('a', LookupKeys.MaxKeyLength + 1)));

    [Fact]
    public void Split_trims_and_drops_empty_items() =>
        Assert.Equal(["module", "feature"], LookupKeys.Split(" module, ,feature,"));

    [Fact]
    public void Check_refuses_and_removes_duplicates()
    {
        Assert.Equal(LookupError.NoKeys, LookupKeys.Check([], out _)!.Error);
        Assert.Equal(LookupError.TooManyKeys, LookupKeys.Check([.. Enumerable.Range(0, 33).Select(i => $"k{i}")], out _)!.Error);
        var malformed = LookupKeys.Check(["ok", "1bad"], out _)!;
        Assert.Equal(LookupError.MalformedKey, malformed.Error);
        Assert.Equal(["1bad"], malformed.Keys);
        Assert.Null(LookupKeys.Check(["a", "A", "b"], out var distinct));
        Assert.Equal(["a", "b"], distinct);
    }

    [Fact]
    public void Each_refusal_has_a_sentence()
    {
        foreach (var error in Enum.GetValues<LookupError>())
        {
            Assert.False(string.IsNullOrWhiteSpace(LookupResult.Failure(error, "x").Describe()));
        }

        Assert.Contains("x, y", LookupResult.Failure(LookupError.UnknownKey, "x", "y").Describe(), StringComparison.Ordinal);
    }
}
