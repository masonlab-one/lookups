namespace MasonLab.Lookups.Tests;

public sealed class EnumLookupsTests
{
    [Fact]
    public void Entries_are_ordered_by_number_and_hide_obsolete_members()
    {
        var entries = EnumLookups.From<Colour>();

        Assert.Equal(["1", "3", "5", "5"], entries.Select(entry => entry.Value));
        Assert.Equal(["Green", "Red", "Blue", "Navy"], entries.Select(entry => entry.Name));
        Assert.DoesNotContain(entries, entry => entry.Name == "Purple");
    }

    [Fact]
    public void Retired_members_and_attributes_are_applied()
    {
        var entries = EnumLookups.From<Colour>(
            isRetired: colour => colour == Colour.Red,
            attributes: colour => colour == Colour.Green
                ? new Dictionary<string, string> { ["hex"] = "#0f0" }
                : new Dictionary<string, string>());

        Assert.Equal(["Green", "Blue", "Navy"], entries.Select(entry => entry.Name));
        Assert.Equal("#0f0", entries[0].Attributes!["hex"]);
        Assert.Null(entries[1].Attributes);
    }

    [Fact]
    public void Relabel_keeps_values_and_names()
    {
        var entries = EnumLookups.Relabel(EnumLookups.From<FileKind>(), new Dictionary<string, string> { ["Csv"] = "CSV" });

        Assert.Equal(["CSV", "Xlsx", "Pdf Report"], entries.Select(entry => entry.Label));
        Assert.Equal("Csv", entries[0].Name);
    }

    [Fact]
    public void Valued_by_name_keeps_order_labels_and_attributes()
    {
        var entries = EnumLookups.ValuedByName(EnumLookups.From<Colour>(
            attributes: colour => colour == Colour.Green ? new Dictionary<string, string> { ["hex"] = "#0f0" } : null));

        Assert.Equal(["Green", "Red", "Blue", "Navy"], entries.Select(entry => entry.Value));
        Assert.Equal(["Green", "Red", "Blue", "Navy"], entries.Select(entry => entry.Label));
        Assert.Equal("#0f0", entries[0].Attributes!["hex"]);
    }

    [Theory]
    [InlineData("DateTime", "Date Time")]
    [InlineData("URLPath", "URL Path")]
    [InlineData("Http2", "Http2")]
    [InlineData("IOError", "IO Error")]
    [InlineData("A", "A")]
    [InlineData("", "")]
    public void Humanize_keeps_acronym_runs_whole(string name, string label) =>
        Assert.Equal(label, EnumLookups.Humanize(name));
}
