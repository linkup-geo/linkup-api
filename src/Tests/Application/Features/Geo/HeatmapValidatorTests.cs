using Application.Features.Geo;
using FluentValidation.TestHelper;

namespace Tests.Application.Features.Geo;

public class GetHeatmapPointsValidatorTests
{
    private readonly GetHeatmapPointsValidator _validator = new();

    [Theory]
    [InlineData(-180, 180, -90, 90, 0)]
    [InlineData(30, 30, 50, 50, 22)]
    public void Accepts_BoundsWithinTheWorld(double minLon, double maxLon, double minLat, double maxLat, int zoom) =>
        _validator.TestValidate(new GetHeatmapPointsQuery(minLon, maxLon, minLat, maxLat, zoom))
            .ShouldNotHaveAnyValidationErrors();

    [Theory]
    [InlineData(-181, 0, 0, 1, 6, "MinLon")]
    [InlineData(0, 181, 0, 1, 6, "MaxLon")]
    [InlineData(0, 1, -91, 0, 6, "MinLat")]
    [InlineData(0, 1, 0, 91, 6, "MaxLat")]
    [InlineData(2, 1, 0, 1, 6, "MinLon")]
    [InlineData(0, 1, 2, 1, 6, "MinLat")]
    [InlineData(0, 1, 0, 1, -1, "Zoom")]
    [InlineData(0, 1, 0, 1, 23, "Zoom")]
    [InlineData(double.NaN, 1, 0, 1, 6, "MinLon")]
    public void Rejects_InvalidBounds(double minLon, double maxLon, double minLat, double maxLat, int zoom, string property) =>
        _validator.TestValidate(new GetHeatmapPointsQuery(minLon, maxLon, minLat, maxLat, zoom))
            .ShouldHaveValidationErrorFor(property);
}
