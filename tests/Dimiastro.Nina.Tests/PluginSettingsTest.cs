using Dimiastro.Nina.Account;
using System.IO;
using Xunit;

namespace Dimiastro.Nina.Tests;

public class PluginSettingsTest {
    private const string Key = "dimi_0123456789abcdef0123456789abcdef0123456789abcdef";

    [Fact]
    public void RecognisesDimiastroKeys() {
        Assert.True(PluginSettings.LooksLikeApiKey(Key));
        Assert.True(PluginSettings.LooksLikeApiKey("  " + Key + "\n"));
        Assert.False(PluginSettings.LooksLikeApiKey(null));
        Assert.False(PluginSettings.LooksLikeApiKey("dimi_123"));
        Assert.False(PluginSettings.LooksLikeApiKey("dimi_" + new string('z', 48)));
        Assert.False(PluginSettings.LooksLikeApiKey("as_" + new string('a', 50)));
    }

    [Theory]
    [InlineData("https://dimiastro.com", true)]
    [InlineData("https://staging.example.org:8443", true)]
    [InlineData("http://localhost:8420", true)]
    [InlineData("http://127.0.0.1:8420", true)]
    [InlineData("http://dimiastro.com", false)]
    [InlineData("http://192.168.1.10:8420", false)]
    [InlineData("https://user:pass@dimiastro.com", false)]
    [InlineData("ftp://dimiastro.com", false)]
    [InlineData("dimiastro.com", false)]
    [InlineData("", false)]
    public void TheKeyNeverTravelsInClearTextOffThisComputer(string url, bool allowed) {
        Assert.Equal(allowed, PluginSettings.IsAllowedServer(url, out _));
    }

    [Fact]
    public void MasksAKey() {
        Assert.Equal("dimi_…cdef", PluginSettings.Mask(Key));
    }

    [Fact]
    public void StoresTheKeyEncryptedAndReadsItBack() {
        var path = Path.Combine(Path.GetTempPath(), $"dimiastro-nina-test-{System.Guid.NewGuid():N}", "settings.json");
        try {
            var settings = new PluginSettings { ServerUrl = "http://localhost:8420" };
            settings.SetApiKey(Key);
            settings.Save(path);

            var onDisk = File.ReadAllText(path);
            Assert.DoesNotContain(Key, onDisk);
            Assert.DoesNotContain("0123456789abcdef", onDisk);

            var loaded = PluginSettings.Load(path);
            Assert.Equal("http://localhost:8420", loaded.ServerUrl);
            Assert.Equal(Key, loaded.GetApiKey());

            loaded.SetApiKey(null);
            Assert.Null(loaded.GetApiKey());
        } finally {
            Directory.Delete(Path.GetDirectoryName(path)!, true);
        }
    }

    [Fact]
    public void AnUnreadableFileStartsOver() {
        var path = Path.Combine(Path.GetTempPath(), $"dimiastro-nina-test-{System.Guid.NewGuid():N}.json");
        File.WriteAllText(path, "{ not json");
        try {
            var loaded = PluginSettings.Load(path);
            Assert.Equal(PluginSettings.DefaultServerUrl, loaded.ServerUrl);
            Assert.Null(loaded.GetApiKey());
        } finally {
            File.Delete(path);
        }
    }
}
