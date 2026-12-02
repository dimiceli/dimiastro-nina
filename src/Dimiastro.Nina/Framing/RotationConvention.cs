using System;

namespace Dimiastro.Nina.Framing;

/// <summary>
/// dimiastro → N.I.N.A. rotation.
///
/// dimiastro: north up, east left, the camera frame turned <b>clockwise</b> on screen by `rotation`, 0° = long side
/// east-west. N.I.N.A.: a position angle (PA), measured from north <b>through east</b> (counter-clockwise on a north-up,
/// east-left view), 0° = the same orientation; its framing assistant draws the frame turned by 360 − PA
/// (FramingAssistantVM.SetCoordinates: RectangleRotation = 360 − dso.RotationPositionAngle), the same direction as
/// dimiastro. Hence PA = 360 − rotation.
///
/// To be confirmed on a real import (asymmetric angle, e.g. 30°): the frame must look the same in both apps. If it is
/// mirrored, this is the only place to change.
/// </summary>
public static class RotationConvention {
    public static double ToNinaPositionAngle(double dimiastroRotation) => Normalize(360 - dimiastroRotation);

    private static double Normalize(double degrees) {
        var d = degrees % 360;
        if (d < 0) d += 360;
        return Math.Abs(d - 360) < 1e-9 ? 0 : d;
    }
}
