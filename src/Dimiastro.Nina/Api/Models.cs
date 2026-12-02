using System.Collections.Generic;

namespace Dimiastro.Nina.Api;

// Shapes of GET /api/nina/targets (contract: dimiastro docs/api-plugin-nina.md). Read with System.Text.Json web
// defaults (camelCase, case-insensitive); unknown fields are ignored, so the API can grow without breaking the plugin.

public sealed record TargetsResponse(Site Site, List<Target> Targets);

public sealed record Site(string Name, double Latitude, double Longitude, string Timezone, double MinAltitude, double MinHours);

public sealed record Target(
    int Id,
    string ObjectId,
    string Code,
    string? Name,
    string Type,
    string? TypeLabel,
    double Ra,
    double Dec,
    double? SizeMajor,
    double? SizeMinor,
    string? Note,
    Setup? Setup,
    Framing Framing,
    Tonight Tonight,
    Season Season);

public sealed record Setup(
    int Id,
    string Name,
    string? Telescope,
    string? Corrector,
    string? Camera,
    double FocalLength,
    double PixelSize,
    int SensorWidth,
    int SensorHeight,
    double FovWidth,
    double FovHeight,
    double Scale,
    List<string>? Filters);

/// <summary>Rotation in dimiastro's convention (see <see cref="Dimiastro.Nina.Framing.RotationConvention"/>).</summary>
public sealed record Framing(
    double Rotation,
    int Cols,
    int Rows,
    bool Manual,
    double Overlap,
    double CenterRa,
    double CenterDec,
    bool Centered,
    List<Panel>? Panels);

public sealed record Panel(string Name, string Label, double Ra, double Dec, string RaText, string DecText);

public sealed record Tonight(double? UsableHours, bool VisibleNow, double? AltitudeNow, string? BestTime, string? Transit);

public sealed record Season(string Status, string? CurrentUntil, string? NextFrom, string? BestDate, double? BestHours);

public sealed record Me(int Id, string Email, string DisplayName);
