namespace Virtuoso.Core.Tests;

using Xunit;

public class KeyCatalogTests
{
    [Theory]
    [InlineData("A", "KeyA")]
    [InlineData("Z", "KeyZ")]
    [InlineData("D0", "Digit0")]
    [InlineData("F1", "F1")]
    [InlineData("Space", "Space")]
    public void Get_ReturnsCorrectBrowserCode(string canonical, string expectedCode)
    {
        var entry = KeyCatalog.Get(canonical);
        Assert.NotNull(entry);
        Assert.Equal(expectedCode, entry.BrowserCode);
    }

    [Fact]
    public void Normalize_ResolvesAliases()
    {
        Assert.Equal("D2", KeyCatalog.Normalize("2"));
        Assert.Equal("D0", KeyCatalog.Normalize("0"));
    }

    [Fact]
    public void FromBrowserCode_RoundTrips()
    {
        foreach (var entry in KeyCatalog.All)
        {
            var found = KeyCatalog.FromBrowserCode(entry.BrowserCode);
            Assert.NotNull(found);
            Assert.Equal(entry.Canonical, found.Canonical);
        }
    }

    [Fact]
    public void IsValid_DetectsInvalidKeys()
    {
        Assert.True(KeyCatalog.IsValid("A"));
        Assert.True(KeyCatalog.IsValid("F12"));
        Assert.False(KeyCatalog.IsValid("InvalidKey"));
    }

    [Theory]
    [InlineData("A", 0x41)]
    [InlineData("Space", 0x20)]
    public void Get_ReturnsCorrectVirtualKey(string canonical, int expectedVk)
    {
        var entry = KeyCatalog.Get(canonical);
        Assert.NotNull(entry);
        Assert.Equal(expectedVk, entry.VirtualKey);
    }

    [Fact]
    public void FromVirtualKey_FindsEntry()
    {
        var entry = KeyCatalog.FromVirtualKey(0x41);
        Assert.NotNull(entry);
        Assert.Equal("A", entry.Canonical);
    }
}
