using CCChaos.Engine.Rendering;
using Xunit;

namespace CCChaos.Engine.Contracts.Tests;

/// <summary>Validação de dimensões/modo e valor padrão do contrato público RenderingSettings.</summary>
public sealed class RenderingSettingsContractTests
{
    [Fact]
    public void ValidDimensionsPassAndDefaultToIntegerScaling()
    {
        var settings = new RenderingSettings { InternalWidth = 384, InternalHeight = 224 };
        settings.Validate();

        Assert.Equal(384, settings.InternalWidth);
        Assert.Equal(224, settings.InternalHeight);
        Assert.Equal(ScalingMode.Integer, settings.ScalingMode);

        var fitted = settings with { ScalingMode = ScalingMode.Fit };
        fitted.Validate();
        Assert.Equal(ScalingMode.Fit, fitted.ScalingMode);
    }

    [Theory]
    [InlineData(0, 224)]
    [InlineData(-1, 224)]
    [InlineData(384, 0)]
    [InlineData(384, -10)]
    public void ValidateRejectsNonPositiveDimensions(int width, int height)
    {
        var settings = new RenderingSettings { InternalWidth = width, InternalHeight = height };
        Assert.Throws<ArgumentOutOfRangeException>(() => settings.Validate());
    }

    [Fact]
    public void ValidateRejectsUndefinedScalingMode()
    {
        var settings = new RenderingSettings
        {
            InternalWidth = 384,
            InternalHeight = 224,
            ScalingMode = (ScalingMode)99,
        };
        Assert.Throws<ArgumentOutOfRangeException>(() => settings.Validate());
    }
}
