using Dimiastro.Nina.Api;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Dimiastro.Nina.Sequencing;

/// <summary>Where a target of a sequence template points: the whole target, or one panel of its mosaic.</summary>
public sealed record PanelChoice(string Name, string Label, double Ra, double Dec) {
    public override string ToString() => Label.Length == 0 ? Name : $"{Name} ({Label})";

    /// <summary>One choice per panel of a mosaic; a single frame gives one choice, the framing center.</summary>
    public static IReadOnlyList<PanelChoice> For(Target target) {
        var f = target.Framing;
        var panels = f.Panels ?? [];
        if (f.Cols * f.Rows > 1 && panels.Count > 1) {
            return panels.Select(p => new PanelChoice(p.Name, p.Label, p.Ra, p.Dec)).ToList();
        }
        return [new PanelChoice(target.Code, string.Empty, f.CenterRa, f.CenterDec)];
    }
}

/// <summary>
/// The first guess for each target of a template: the panel its name refers to ("NGC 7000 Panneau 3", "M 31 Panel 2 120s",
/// "Tile 4"), otherwise the panels in turn. The user can change every guess before opening the sequence.
/// </summary>
public static partial class PanelGuess {
    [GeneratedRegex(@"\b(?:panneau|panel|tile|p)\s*[#n°]?\s*(\d+)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PanelNumber();

    /// <summary>Index (0-based) of the panel for each template target name.</summary>
    public static IReadOnlyList<int> Guess(IReadOnlyList<string> containerNames, int panelCount) {
        var guesses = new List<int>(containerNames.Count);
        for (var i = 0; i < containerNames.Count; i++) {
            var match = PanelNumber().Match(containerNames[i] ?? string.Empty);
            if (match.Success && int.TryParse(match.Groups[1].Value, out var n) && n >= 1 && n <= panelCount) {
                guesses.Add(n - 1);
            } else {
                guesses.Add(panelCount == 0 ? 0 : i % panelCount);
            }
        }
        return guesses;
    }

    /// <summary>
    /// The name of each target once filled: the panel's name, followed by the template's own name when several targets of
    /// the template point to the same panel (one per exposure length, for example), so they stay apart in the sequencer.
    /// </summary>
    public static IReadOnlyList<string> Names(IReadOnlyList<string> containerNames, IReadOnlyList<PanelChoice> chosen) {
        var shared = chosen.GroupBy(c => c.Name).Where(g => g.Count() > 1).Select(g => g.Key).ToHashSet();
        return chosen.Select((c, i) => shared.Contains(c.Name) && !string.IsNullOrWhiteSpace(containerNames[i]) ? $"{c.Name} ({containerNames[i].Trim()})" : c.Name).ToList();
    }

    /// <summary>The panels no target of the template points to.</summary>
    public static IReadOnlyList<PanelChoice> Unused(IReadOnlyList<PanelChoice> panels, IEnumerable<PanelChoice> chosen) {
        var used = chosen.ToHashSet();
        return panels.Where(p => !used.Contains(p)).ToList();
    }
}
