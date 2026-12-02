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
///
/// The frame size comes from the dimiastro setup the target was framed with: focal length, pixel size and sensor size
/// are set on the assistant (its working values: FocalLength and CameraPixelSize are never written back to the profile,
/// CameraWidth/Height and FieldOfView are the framing assistant's own settings, replaced when a camera connects). The
/// profile's telescope and camera settings stay untouched.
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
            // the frame of the plan, whatever the profile says (or does not say: no focal length = no framing at all)
            if (setup.FocalLength > 0) framing.FocalLength = setup.FocalLength;
            if (setup.PixelSize > 0) framing.CameraPixelSize = setup.PixelSize;
            if (setup.SensorWidth > 0) framing.CameraWidth = setup.SensorWidth;
            if (setup.SensorHeight > 0) framing.CameraHeight = setup.SensorHeight;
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
    /// The framing follows the dimiastro setup; when the N.I.N.A. profile describes other optics (or none), say so: centering
    /// and plate solving use the profile, so it has to match the rig before imaging. The plugin never changes it.
    /// </summary>
    public string? ProfileMismatch(Setup? setup) {
        if (setup is null) return null;
        var focal = profiles.ActiveProfile.TelescopeSettings.FocalLength;
        var pixel = profiles.ActiveProfile.CameraSettings.PixelSize;
        if (double.IsNaN(focal) || focal <= 0) {
            return $"No focal length in the N.I.N.A. profile: framing uses the dimiastro setup ({setup.FocalLength:0} mm). Set it in Options > Equipment > Telescope before centering or plate solving.";
        }
        bool Differs(double a, double b) => a > 0 && b > 0 && Math.Abs(a - b) / b > 0.02;
        if (Differs(focal, setup.FocalLength) || Differs(pixel, setup.PixelSize)) {
            return $"N.I.N.A. profile: {focal:0} mm, {pixel:0.##} µm; framing uses the dimiastro setup “{setup.Name}” ({setup.FocalLength:0} mm, {setup.PixelSize:0.##} µm). Centering and plate solving use the profile.";
        }
        return null;
    }
}
