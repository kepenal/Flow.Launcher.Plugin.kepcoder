using System.IO;
using System.Text.Json;
using Kepcoder;
using Xunit;

namespace Kepcoder.Tests;

public class ParityTests
{
    private sealed record Expected(string Title, string SubTitle, string? Copy, string? Query);
    private sealed record Case(string Search, string Language, bool Uppercase, bool ShowHashes, bool ShowCiphers, List<Expected> Rows);

    private static readonly List<Case> Cases = JsonSerializer.Deserialize<List<Case>>(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "golden.json")),
        new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;

    [Fact]
    public void MatchesTheRecordedAnswers()
    {
        Assert.True(Cases.Count > 200);
        var failures = new List<string>();
        foreach (var item in Cases)
        {
            var options = new Options(item.Language, "kc", item.Uppercase, item.ShowHashes, item.ShowCiphers);
            var actual = Engine.Query(item.Search, options)
                .Select(r => new Expected(r.Title, r.SubTitle, r.Copy, r.NextQuery)).ToList();
            if (actual.SequenceEqual(item.Rows)) continue;
            var at = Enumerable.Range(0, Math.Max(actual.Count, item.Rows.Count))
                .First(i => i >= actual.Count || i >= item.Rows.Count || actual[i] != item.Rows[i]);
            failures.Add($"[{item.Language}] {JsonSerializer.Serialize(item.Search)} row {at}: expected " +
                         $"{(at < item.Rows.Count ? item.Rows[at].ToString() : "nothing")} got {(at < actual.Count ? actual[at].ToString() : "nothing")}");
        }
        Assert.True(failures.Count == 0, $"{failures.Count} differences\n" + string.Join("\n", failures.Take(12)));
    }

    [Fact]
    public void EveryRowHasAPanel()
    {
        foreach (var item in Cases)
        {
            var rows = Engine.Query(item.Search, new Options(item.Language, "kc"));
            Assert.All(rows, r => Assert.Contains(r.Panel, s => s.Value.Trim().Length > 0));
        }
    }
}

public class PanelTests
{
    private static IReadOnlyList<Section> Panel(string search, int index = 0, string keyword = "kc") =>
        Engine.Query(search, new Options("en", keyword))[index].Panel;

    private static string Text(IEnumerable<Section> panel) => string.Join("\n", panel.Select(s => s.Label + "\n" + s.Value));

    [Fact]
    public void NumberCardMatchesTheRequestedLayout()
    {
        var panel = Panel("4545645632134654654654897");
        Assert.Equal(new[] { "Decimal", "Formatted", "Hex", "Binary", "Octal" }, panel.Select(s => s.Label));
        Assert.Equal("4,545,645,632,134,654,654,654,897", panel[1].Value);
        Assert.Equal("0x3C293F18843B8BA7BA9B1", panel[2].Value);
        Assert.Equal(SectionKind.Bits, panel[3].Kind);
        Assert.StartsWith("00000011 11000010 10010011", panel[3].Value);
        Assert.True(panel.All(s => s.Copyable));
    }

    [Fact]
    public void ResultPanelHoldsTheWholeValue()
    {
        var text = new string('a', 2000);
        var panel = Panel("encode hex " + text);
        Assert.Equal(string.Concat(Enumerable.Repeat("61", 2000)), panel[0].Value);
        Assert.True(panel[0].Copyable);
        Assert.Contains("kc decode hex", Text(panel));
    }

    [Fact]
    public void BinaryResultsAreDrawnAsBits() => Assert.Equal(SectionKind.Bits, Panel("encode binary hi")[0].Kind);

    [Fact]
    public void GuideFollowsTheKeyword()
    {
        Assert.Contains("code encode", Text(Panel("", keyword: "code")));
        Assert.DoesNotContain("kc ", Text(Panel("", keyword: "")));
    }

    [Fact]
    public void JwtPayloadIsShownIndented() =>
        Assert.Contains("\n  \"name\": \"John Doe\"", Text(Panel("decode eyJhbGciOiJIUzI1NiJ9.eyJuYW1lIjoiSm9obiBEb2UifQ.x")));
}

public class QueryTextTests
{
    [Theory]
    [InlineData("kc encode hex  a  b ", "kc", "encode hex  a  b ")]
    [InlineData("kc", "kc", "")]
    [InlineData("kc ", "kc", "")]
    [InlineData("  kc encode x", "kc", "encode x")]
    [InlineData("encode x", "", "encode x")]
    [InlineData("encode x", "*", "encode x")]
    public void KeepsTheTextExactlyAsTyped(string raw, string keyword, string expected) =>
        Assert.Equal(expected, Engine.SearchText(raw, keyword));
}
