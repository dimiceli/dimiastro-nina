using Dimiastro.Nina.Api;
using Dimiastro.Nina.Sequencing;
using System.IO;
using System.Linq;
using System.Text.Json;
using Xunit;

namespace Dimiastro.Nina.Tests;

public class PanelChoiceTest {
    private static Target Target(string objectId) =>
        JsonSerializer.Deserialize<TargetsResponse>(File.ReadAllText(Path.Combine("Fixtures", "targets.json")), DimiastroClient.Json)!
            .Targets.Single(t => t.ObjectId == objectId);

    [Fact]
    public void AMosaicOffersEachPanelWithItsCenter() {
        var m31 = Target("m31");
        var panels = PanelChoice.For(m31);
        Assert.Equal(["M 31 Panel 1", "M 31 Panel 2"], panels.Select(p => p.Name));
        Assert.Equal(m31.Framing.Panels![1].Ra, panels[1].Ra, 9);
        Assert.Equal("M 31 Panel 2 (A2)", panels[1].ToString());
    }

    [Fact]
    public void ASingleFrameOffersItsFramingCenterOnly() {
        var m42 = Target("m42");
        var only = Assert.Single(PanelChoice.For(m42));
        Assert.Equal("M 42", only.Name);
        Assert.Equal(m42.Framing.CenterDec, only.Dec, 9);
    }

    [Fact]
    public void TheTemplateNamesPointToTheirPanel() {
        // names from real templates: panels out of order, double spaces, exposure lengths after the panel
        string[] names = ["NGC 7000  Panneau 1", "NGC 7000 Panneau 2", "SNR G074.0-08.5 Panneau 4", "M 31 Panneau 2 120s", "Tile 3"];
        Assert.Equal([0, 1, 3, 1, 2], PanelGuess.Guess(names, 4));
    }

    [Fact]
    public void WithoutAPanelInTheNameThePanelsAreTakenInTurn() {
        string[] names = ["M 16", "NGC 7023 Nebuleuse Iris", "Panneau 9", "Lights"];
        Assert.Equal([0, 1, 0, 1], PanelGuess.Guess(names, 2));
        Assert.Equal([0, 0, 0, 0], PanelGuess.Guess(names, 1));
    }

    [Fact]
    public void TargetsSharingAPanelKeepTheirTemplateNameApart() {
        var panels = PanelChoice.For(Target("m31"));
        string[] template = ["M 31 Panneau 1 120s", "M 31 Panneau 1 30s", "M 31 Panneau 2 120s"];
        var names = PanelGuess.Names(template, [panels[0], panels[0], panels[1]]);
        Assert.Equal(["M 31 Panel 1 (M 31 Panneau 1 120s)", "M 31 Panel 1 (M 31 Panneau 1 30s)", "M 31 Panel 2"], names);
    }

    [Fact]
    public void PanelsWithoutATargetAreReported() {
        var panels = PanelChoice.For(Target("ngc7000"));
        var unused = PanelGuess.Unused(panels, [panels[0], panels[0]]);
        Assert.Equal("NGC 7000 Panel 2", Assert.Single(unused).Name);
    }
}
