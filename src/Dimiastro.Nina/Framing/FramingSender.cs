using Dimiastro.Nina.Api;
using NINA.Astrometry;
using NINA.Core.Enum;
using NINA.Profile.Interfaces;
using NINA.WPF.Base.Interfaces.Mediator;
using NINA.WPF.Base.Interfaces.ViewModel;
using System;
using System.Threading.Tasks;

namespace Dimiastro.Nina.Framing;

/// <summary>
/// Sends a dimiastro target to N.I.N.A.'s framing assistant, the way N.I.N.A.'s own Sky Atlas does
/// (SkyAtlasVM.SetFramingAssistantCoordinatesCommand): switch tab, set the mosaic, then SetCoordinates with the
/// position angle. The assistant recomputes the panels around the center from its panel counts and overlap.
/// </summary>
public sealed class FramingSender(IFramingAssistantVM framing, IApplicationMediator application, IProfileService profiles) {
    /// <summary>The sky image must cover the whole mosaic, with some margin around it.</summary>
    private const double FieldMargin = 1.5;

    public async Task<bool> SendAsync(Target target) {
        var f = target.Framing;
        var coordinates = new Coordinates(Angle.ByDegree(f.CenterRa), Angle.ByDegree(f.CenterDec), Epoch.J2000);
        var dso = new DeepSkyObject(target.Code, coordinates, profiles.ActiveProfile.AstrometrySettings.Horizon) {
            Name = DisplayName(target),
            RotationPositionAngle = RotationConvention.ToNinaPositionAngle(f.Rotation),
        };

        application.ChangeTab(ApplicationTab.FRAMINGASSISTANT);

        // mosaic first: SetCoordinates loads the image and computes the frame with these values
        framing.SelectedOverlapUnit = "%";
        framing.OverlapPercentage = f.Overlap;
        framing.HorizontalPanels = Math.Max(1, f.Cols);
        framing.VerticalPanels = Math.Max(1, f.Rows);
        if (target.Setup is { } setup) {
            var needed = Math.Max(setup.FovWidth * f.Cols, setup.FovHeight * f.Rows) * FieldMargin;
            if (framing.FieldOfView < needed) {
                framing.FieldOfView = Math.Ceiling(needed);
            }
        }

        return await framing.SetCoordinates(dso);
    }

    /// <summary>"M 31 · Galaxie d'Andromède", or the code alone.</summary>
    public static string DisplayName(Target target) =>
        string.IsNullOrWhiteSpace(target.Name) || target.Name == target.Code ? target.Code : $"{target.Code} · {target.Name}";

    /// <summary>
    /// When N.I.N.A.'s profile (used by the framing assistant) does not describe the dimiastro setup the target was
    /// framed with, the frames will not match: say so (the plugin never changes the profile).
    /// </summary>
    public string? ProfileMismatch(Setup? setup) {
        if (setup is null) return null;
        var focal = framing.FocalLength;
        var pixel = framing.CameraPixelSize;
        bool Differs(double a, double b) => a > 0 && b > 0 && Math.Abs(a - b) / b > 0.02;
        if (Differs(focal, setup.FocalLength) || Differs(pixel, setup.PixelSize)) {
            return $"N.I.N.A. profile: {focal:0} mm, {pixel:0.##} µm. dimiastro setup “{setup.Name}”: {setup.FocalLength:0} mm, {setup.PixelSize:0.##} µm. The frames will differ.";
        }
        return null;
    }
}
