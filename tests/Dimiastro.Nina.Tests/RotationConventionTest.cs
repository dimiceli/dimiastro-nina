using Dimiastro.Nina.Framing;
using Xunit;

namespace Dimiastro.Nina.Tests;

public class RotationConventionTest {
    [Theory]
    [InlineData(0, 0)]
    [InlineData(30, 330)]
    [InlineData(90, 270)]
    [InlineData(180, 180)]
    [InlineData(359, 1)]
    [InlineData(360, 0)]
    [InlineData(-30, 30)]
    public void DimiastroClockwiseRotationBecomesNinaPositionAngle(double rotation, double positionAngle) {
        Assert.Equal(positionAngle, RotationConvention.ToNinaPositionAngle(rotation), 9);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(30)]
    [InlineData(275.5)]
    public void TheFramingAssistantDrawsTheDimiastroAngle(double rotation) {
        // FramingAssistantVM.SetCoordinates: RectangleRotation = 360 - dso.RotationPositionAngle
        var drawn = (360 - RotationConvention.ToNinaPositionAngle(rotation)) % 360;
        Assert.Equal(rotation, drawn, 9);
    }
}
