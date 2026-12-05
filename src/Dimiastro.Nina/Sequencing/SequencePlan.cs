using Dimiastro.Nina.Api;
using Dimiastro.Nina.Framing;
using NINA.Core.Utility;
using System.Collections.Generic;
using System.Linq;

namespace Dimiastro.Nina.Sequencing;

/// <summary>One target of the template, and the panel of the mosaic it will image.</summary>
public sealed class TemplateSlot(string templateName, IReadOnlyList<PanelChoice> panels, PanelChoice selected, System.Action changed) : BaseINPC {
    private PanelChoice selected = selected;

    /// <summary>The target's name in the template, as the user saved it.</summary>
    public string TemplateName { get; } = templateName;
    public IReadOnlyList<PanelChoice> Panels { get; } = panels;

    public PanelChoice Selected {
        get => selected;
        set {
            if (value is null || value == selected) return;
            selected = value;
            RaisePropertyChanged();
            changed();
        }
    }
}

/// <summary>
/// A dimiastro target poured into a sequence template: one slot per target of the template, each pointing to a panel
/// of the mosaic (or to the single frame), with the panels left without any slot.
/// </summary>
public sealed class SequencePlan : BaseINPC {
    private string unusedPanels = string.Empty;

    public SequencePlan(Target target, LoadedTemplate template) {
        Target = target;
        Template = template;
        var panels = PanelChoice.For(target);
        var names = template.Targets.Select(t => t.Name ?? string.Empty).ToList();
        var guesses = PanelGuess.Guess(names, panels.Count);
        Slots = names.Select((name, i) => new TemplateSlot(name, panels, panels[guesses[i]], UpdateUnused)).ToList();
        UpdateUnused();
    }

    public Target Target { get; }
    public LoadedTemplate Template { get; }
    public IReadOnlyList<TemplateSlot> Slots { get; }

    public bool IsMosaic => Slots.FirstOrDefault()?.Panels.Count > 1;

    public string TemplateFile => System.IO.Path.GetFileName(Template.Path);

    public string Summary => Slots.Count switch {
        0 => "This template has no target: nothing to fill.",
        1 when !IsMosaic => "The template's target gets this target's center and rotation.",
        1 => "The template has one target: choose the panel it images.",
        _ when !IsMosaic => $"The template's {Slots.Count} targets all get this target's center and rotation.",
        _ => $"The template has {Slots.Count} targets: choose the panel each one images.",
    };

    /// <summary>"Not in this sequence: M 31 Panel 2 (A2)", or empty.</summary>
    public string UnusedPanels {
        get => unusedPanels;
        private set { unusedPanels = value; RaisePropertyChanged(); RaisePropertyChanged(nameof(HasUnusedPanels)); }
    }

    public bool HasUnusedPanels => unusedPanels.Length > 0;

    public bool CanOpen => Slots.Count > 0;

    private void UpdateUnused() {
        if (!IsMosaic) {
            UnusedPanels = string.Empty;
            return;
        }
        var unused = PanelGuess.Unused(Slots[0].Panels, Slots.Select(s => s.Selected));
        UnusedPanels = unused.Count == 0 ? string.Empty : $"Not in this sequence: {string.Join(", ", unused)}.";
    }

    /// <summary>What each target of the template becomes, in N.I.N.A.'s rotation convention.</summary>
    public IReadOnlyList<TargetFill> Fills() {
        var chosen = Slots.Select(s => s.Selected).ToList();
        var names = PanelGuess.Names(Slots.Select(s => s.TemplateName).ToList(), chosen);
        var positionAngle = RotationConvention.ToNinaPositionAngle(Target.Framing.Rotation);
        return chosen.Select((c, i) => new TargetFill(names[i], c.Ra, c.Dec, positionAngle)).ToList();
    }
}
