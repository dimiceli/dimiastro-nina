using Dimiastro.Nina.Api;
using System.IO;
using System.Linq;
using System.Text.Json;
using Xunit;

namespace Dimiastro.Nina.Tests;

/// <summary>A real answer of GET /api/nina/targets (dev data: M 31 mosaic 2×1 at 30°, NGC 7000, M 42).</summary>
public class ApiModelsTest {
    private static TargetsResponse Load() =>
        JsonSerializer.Deserialize<TargetsResponse>(File.ReadAllText(Path.Combine("Fixtures", "targets.json")), DimiastroClient.Json)!;

    [Fact]
    public void ReadsTheTargetList() {
        var response = Load();
        Assert.False(string.IsNullOrEmpty(response.Site.Name));
        Assert.Equal(3, response.Targets.Count);

        var m31 = response.Targets.Single(t => t.ObjectId == "m31");
        Assert.Equal("M 31", m31.Code);
        Assert.Equal(30, m31.Framing.Rotation);
        Assert.Equal(2, m31.Framing.Cols);
        Assert.Equal(1, m31.Framing.Rows);
        Assert.Equal(0.15, m31.Framing.Overlap, 9);
        Assert.Equal(2, m31.Framing.Panels!.Count);
        Assert.NotNull(m31.Setup);
        Assert.Equal(350, m31.Setup!.FocalLength);
        Assert.Equal(3.76, m31.Setup.PixelSize, 9);
        Assert.False(string.IsNullOrEmpty(m31.Season.Status));
    }
}
