using Application.Common.Interfaces;
using Application.Common.Results;
using Application.Features.Geo;
using Microsoft.Extensions.Caching.Memory;
using Moq;

namespace Tests.Application.Features.Geo;

public class ReverseGeocodeTests
{
    private readonly Mock<IGeocoder> _geocoder = new();

    [Fact]
    public async Task ReturnsPlaceName()
    {
        _geocoder.Setup(g => g.ReverseGeocodeAsync(50, 30, It.IsAny<CancellationToken>())).ReturnsAsync("Kyiv");

        var result = await new ReverseGeocodeHandler(_geocoder.Object).Handle(new ReverseGeocodeQuery(50, 30), default);

        Assert.Equal("Kyiv", result.Value);
    }

    [Fact]
    public async Task GeocoderFailure_IsGenericFailure()
    {
        _geocoder.Setup(g => g.ReverseGeocodeAsync(It.IsAny<double>(), It.IsAny<double>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);

        var result = await new ReverseGeocodeHandler(_geocoder.Object).Handle(new ReverseGeocodeQuery(50, 30), default);

        Assert.Equal(ErrorType.Failure, result.Error!.Type);
        Assert.Equal("Failed to reverse geocode", result.Error.Message);
    }

    [Theory]
    [InlineData(0, 0, true)]
    [InlineData(-90, 180, true)]
    [InlineData(91, 0, false)]
    [InlineData(0, -181, false)]
    public void Validator_RequiresRealCoordinates(double lat, double lon, bool valid) =>
        Assert.Equal(valid, new ReverseGeocodeValidator().Validate(new ReverseGeocodeQuery(lat, lon)).IsValid);
}

public class GetPostClustersTests
{
    [Fact]
    public async Task EmptyCache_ReturnsNoClusters()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());

        var result = await new GetPostClustersHandler(cache).Handle(new GetPostClustersQuery(), default);

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value);
    }

    [Fact]
    public async Task ReturnsTheClustersPublishedByTheRefresh()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var clusters = new List<ClusterDto> { new(1, "Kyiv", 50.4, 30.5, 12) };
        cache.Set(ClusterCache.Key, clusters);

        var result = await new GetPostClustersHandler(cache).Handle(new GetPostClustersQuery(), default);

        Assert.Same(clusters, result.Value);
    }
}

public class GetUserPostLocationsValidatorTests
{
    [Theory]
    [InlineData("user-1", true)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Validator_RequiresUserId(string? userId, bool valid) =>
        Assert.Equal(valid, new GetUserPostLocationsValidator().Validate(new GetUserPostLocationsQuery(userId!)).IsValid);
}
