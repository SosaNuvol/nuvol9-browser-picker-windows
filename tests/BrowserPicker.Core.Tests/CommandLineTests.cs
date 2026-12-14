using Nuvol9.BrowserPicker.Core;

namespace BrowserPicker.Core.Tests;

[TestClass]
public sealed class CommandLineTests
{
    [TestMethod]
    public void SplitsWithQuotes()
    {
        CollectionAssert.AreEqual(
            new[] { "--profile-directory=Profile 2", "--incognito" },
            CommandLine.Split("--profile-directory=\"Profile 2\"  --incognito"));
        CollectionAssert.AreEqual(new[] { "-P", "Work Stuff" }, CommandLine.Split("-P \"Work Stuff\""));
        Assert.IsEmpty(CommandLine.Split("   "));
    }

    [TestMethod]
    public void JoinRoundTrips()
    {
        var args = new List<string> { "-P", "Work Stuff", "--new-window" };
        CollectionAssert.AreEqual(args, CommandLine.Split(CommandLine.Join(args)));
    }

    [TestMethod]
    public void ExecutableFromRegistryCommand()
    {
        Assert.AreEqual(
            @"C:\Program Files\Google\Chrome\Application\chrome.exe",
            CommandLine.ExecutableFromCommand("\"C:\\Program Files\\Google\\Chrome\\Application\\chrome.exe\" --single-argument %1"));
        Assert.IsNull(CommandLine.ExecutableFromCommand(null));
    }
}
