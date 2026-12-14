using Nuvol9.BrowserPicker.Core;

namespace BrowserPicker.Core.Tests;

[TestClass]
public sealed class RuleEngineTests
{
    private static Uri U(string s) => new(s);

    [TestMethod]
    [DataRow("https://github.com/x", "github.com", true)]
    [DataRow("https://gist.github.com/x", "github.com", true)]
    [DataRow("https://gist.github.com/x", "*.github.com", true)]
    [DataRow("https://notgithub.com/x", "github.com", false)]
    [DataRow("https://github.com.evil.io/", "github.com", false)]
    [DataRow("https://portal.azure.com/", "github.com, azure.com", true)]
    [DataRow("https://GitHub.COM/", "github.com", true)]
    [DataRow("https://github.com/", "https://github.com/foo", true)]
    public void Domain(string url, string pattern, bool expected) =>
        Assert.AreEqual(expected, RuleEngine.DomainMatches(U(url), pattern));

    [TestMethod]
    public void FirstEnabledRuleWins()
    {
        var rules = new List<RoutingRule>
        {
            new() { Kind = MatchKind.Domain, Pattern = "example.com", BrowserId = "disabled", Enabled = false },
            new() { Kind = MatchKind.UrlContains, Pattern = "/admin", BrowserId = "a" },
            new() { Kind = MatchKind.Domain, Pattern = "example.com", BrowserId = "b" },
        };

        Assert.AreEqual("a", RuleEngine.FindMatch(rules, U("https://example.com/admin/x"), null)?.BrowserId);
        Assert.AreEqual("b", RuleEngine.FindMatch(rules, U("https://example.com/home"), null)?.BrowserId);
        Assert.IsNull(RuleEngine.FindMatch(rules, U("https://other.org/"), null));
    }

    [TestMethod]
    public void PrefixAndRegex()
    {
        var prefix = new RoutingRule { Kind = MatchKind.UrlPrefix, Pattern = "https://portal.azure.com/" };
        Assert.IsTrue(RuleEngine.IsMatch(prefix, U("https://portal.azure.com/#home"), null));
        Assert.IsFalse(RuleEngine.IsMatch(prefix, U("https://azure.com/"), null));

        var regex = new RoutingRule { Kind = MatchKind.Regex, Pattern = @"^https://(dev|qa)\.contoso\.com/" };
        Assert.IsTrue(RuleEngine.IsMatch(regex, U("https://QA.contoso.com/x"), null));
        Assert.IsFalse(RuleEngine.IsMatch(regex, U("https://prod.contoso.com/x"), null));

        var broken = new RoutingRule { Kind = MatchKind.Regex, Pattern = "([" };
        Assert.IsFalse(RuleEngine.IsMatch(broken, U("https://x.com/"), null));
        Assert.IsNotNull(RuleEngine.Validate(MatchKind.Regex, "(["));
        Assert.IsNull(RuleEngine.Validate(MatchKind.Regex, "abc"));
        Assert.IsNotNull(RuleEngine.Validate(MatchKind.Domain, "  "));
    }

    [TestMethod]
    [DataRow("OUTLOOK", "outlook", true)]
    [DataRow("outlook", "OUTLOOK.EXE", true)]
    [DataRow("ms-teams", "slack, ms-teams", true)]
    [DataRow("explorer", "outlook", false)]
    [DataRow(null, "outlook", false)]
    public void SourceApp(string? app, string pattern, bool expected) =>
        Assert.AreEqual(expected, RuleEngine.SourceAppMatches(app, pattern));

    [TestMethod]
    public void EmptyPatternNeverMatches()
    {
        foreach (var kind in Enum.GetValues<MatchKind>())
        {
            Assert.IsFalse(RuleEngine.IsMatch(new RoutingRule { Kind = kind, Pattern = " " }, U("https://a.com/"), "outlook"));
        }
    }
}
