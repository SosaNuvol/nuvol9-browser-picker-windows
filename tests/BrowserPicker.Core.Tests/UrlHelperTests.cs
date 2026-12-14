using Nuvol9.BrowserPicker.Core;

namespace BrowserPicker.Core.Tests;

[TestClass]
public sealed class UrlHelperTests
{
    [TestMethod]
    [DataRow("https://example.com/a?b=c", true)]
    [DataRow("http://example.com", true)]
    [DataRow("\"https://example.com/quoted\"", true)]
    [DataRow("javascript:alert(1)", false)]
    [DataRow("ftp://example.com/file", false)]
    [DataRow("ms-settings:defaultapps", false)]
    [DataRow("file:///C:/Windows/System32/calc.exe", false)]
    [DataRow("", false)]
    [DataRow("not a url", false)]
    [DataRow("https://", false)]
    public void OnlyWebLinksAreAccepted(string input, bool expected) =>
        Assert.AreEqual(expected, UrlHelper.TryParseIncoming(input, out _));

    [TestMethod]
    public void LocalHtmlFilesAreAccepted()
    {
        if (!OperatingSystem.IsWindows())
        {
            Assert.IsTrue(UrlHelper.TryParseIncoming("/tmp/page.html", out var unix));
            Assert.IsTrue(unix!.IsFile);
            Assert.IsFalse(UrlHelper.TryParseIncoming("/tmp/run.sh", out _));
            return;
        }

        Assert.IsTrue(UrlHelper.TryParseIncoming(@"C:\Users\me\page.html", out var win));
        Assert.IsTrue(win!.IsFile);
        Assert.IsFalse(UrlHelper.TryParseIncoming(@"C:\Windows\System32\calc.exe", out _));
    }

    [TestMethod]
    public void UnwrapsSafeLinks()
    {
        var wrapped = new Uri("https://nam12.safelinks.protection.outlook.com/?url=https%3A%2F%2Fgithub.com%2Fx%3Fa%3D1&data=05%7C01&reserved=0");
        var real = UrlHelper.UnwrapSafeLinks(wrapped);
        Assert.AreEqual("https://github.com/x?a=1", real.AbsoluteUri);
    }

    [TestMethod]
    public void SafeLinkWithBadTargetIsLeftAlone()
    {
        var wrapped = new Uri("https://nam12.safelinks.protection.outlook.com/?url=javascript%3Aalert(1)");
        Assert.AreEqual(wrapped, UrlHelper.UnwrapSafeLinks(wrapped));
    }

    [TestMethod]
    public void NormalLinksAreNotUnwrapped()
    {
        var url = new Uri("https://example.com/?url=https%3A%2F%2Fevil.com");
        Assert.AreEqual(url, UrlHelper.UnwrapSafeLinks(url));
    }
}
