using Nuvol9.BrowserPicker.Core;

namespace BrowserPicker.Core.Tests;

[TestClass]
public sealed class ConfigAndBrowserListTests
{
    [TestMethod]
    public void SaveAndLoadRoundTrip()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "config.json");
        try
        {
            var store = new ConfigStore(path);
            Assert.IsEmpty(store.Load().Rules);

            var config = new AppConfig
            {
                FallbackBrowserId = "edge",
                Browsers = [new BrowserEntry { Id = "edge", Name = "Edge", ExecutablePath = @"C:\edge.exe", Arguments = ["--inprivate"] }],
                Rules = [new RoutingRule { Kind = MatchKind.Regex, Pattern = "x", BrowserId = "edge" }],
            };
            store.Save(config);

            var loaded = store.Load();
            Assert.AreEqual("edge", loaded.FallbackBrowserId);
            Assert.AreEqual(MatchKind.Regex, loaded.Rules[0].Kind);
            Assert.AreEqual("--inprivate", loaded.Browsers[0].Arguments[0]);
            StringAssert.Contains(File.ReadAllText(path), "\"Regex\"");
        }
        finally
        {
            Directory.Delete(Path.GetDirectoryName(path)!, recursive: true);
        }
    }

    [TestMethod]
    public void BrokenFileIsBackedUpNotLost()
    {
        var dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var path = Path.Combine(dir, "config.json");
            File.WriteAllText(path, "{ not json");
            var config = new ConfigStore(path).Load();
            Assert.IsEmpty(config.Browsers);
            Assert.HasCount(1, Directory.GetFiles(dir, "config.json.broken-*"));
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [TestMethod]
    public void MergeKeepsCustomAndUserChoices()
    {
        var saved = new List<BrowserEntry>
        {
            new() { Id = "chrome", Name = "My Chrome", ExecutablePath = "c.exe", Hidden = true },
            new() { Id = "gone", Name = "Uninstalled", ExecutablePath = "g.exe" },
            new() { Id = "custom1", Name = "Chrome Incognito", ExecutablePath = "c.exe", Arguments = ["--incognito"], IsCustom = true },
        };
        var discovered = new List<BrowserEntry>
        {
            new() { Id = "chrome", Name = "Google Chrome", ExecutablePath = "c2.exe" },
            new() { Id = "firefox", Name = "Firefox", ExecutablePath = "f.exe" },
        };

        var merged = BrowserList.Merge(saved, discovered);

        CollectionAssert.AreEqual(new[] { "chrome", "firefox", "custom1" }, merged.Select(b => b.Id).ToArray());
        Assert.AreEqual("My Chrome", merged[0].Name);
        Assert.IsTrue(merged[0].Hidden);
        Assert.AreEqual("c2.exe", merged[0].ExecutablePath);
    }
}
