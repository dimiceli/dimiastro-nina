using CommunityToolkit.Mvvm.Input;
using Dimiastro.Nina.Api;
using Dimiastro.Nina.Framing;
using System;
using System.Globalization;

namespace Dimiastro.Nina.Dockables;

/// <summary>One row of the panel: a target of the account's list, worded for display.</summary>
public sealed class TargetItem(Target target, IRelayCommand frameCommand, IRelayCommand sequenceCommand, string? profileMismatch) {
    public Target Target { get; } = target;
    public IRelayCommand FrameCommand { get; } = frameCommand;
    public IRelayCommand SequenceCommand { get; } = sequenceCommand;

    public string Title => FramingSender.DisplayName(Target);

    public string TypeLabel => Target.TypeLabel ?? Target.Type;

    /// <summary>"Tonight: 7.8 h usable, best around 20:50" / "Visible now (42°)" / season status.</summary>
    public string Tonight {
        get {
            var t = Target.Tonight;
            if (t.UsableHours is > 0) {
                var best = DateTimeOffset.TryParse(t.BestTime, CultureInfo.InvariantCulture, DateTimeStyles.None, out var b) ? $", best around {b.ToLocalTime():HH:mm}" : string.Empty;
                var now = t.VisibleNow && t.AltitudeNow is { } alt ? $" · up now ({alt:0}°)" : string.Empty;
                return $"Tonight: {t.UsableHours:0.#} h usable{best}{now}";
            }
            return Target.Season.Status switch {
                "soon" => $"Not tonight · from {ShortDate(Target.Season.NextFrom)}",
                "later" => $"Not tonight · next window {ShortDate(Target.Season.NextFrom)}",
                "never" => "Out of reach from this place",
                _ => "Not usable tonight",
            };
        }
    }

    /// <summary>"Mosaic 2×1 · 30° · Mon setup" / "Single frame · 0° · Mon setup".</summary>
    public string Framing {
        get {
            var f = Target.Framing;
            var layout = f.Cols * f.Rows > 1 ? $"Mosaic {f.Cols}×{f.Rows}" : "Single frame";
            var setup = Target.Setup is { } s ? $" · {s.Name}" : " · setup deleted (center only)";
            return $"{layout} · {f.Rotation:0.#}°{setup}";
        }
    }

    public string? Warning { get; } = profileMismatch;
    public bool HasWarning => Warning is not null;

    public bool Tonightable => Target.Tonight.UsableHours is > 0;

    private static string ShortDate(string? iso) =>
        DateTime.TryParse(iso, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d.ToString("d MMM", CultureInfo.CurrentUICulture) : "later";
}
