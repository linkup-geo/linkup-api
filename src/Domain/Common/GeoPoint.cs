using NetTopologySuite;
using NetTopologySuite.Geometries;

namespace Domain.Common;

public static class GeoPoint
{
    private static readonly GeometryFactory Factory = NtsGeometryServices.Instance.CreateGeometryFactory(srid: 4326);

    /// <summary>A WGS 84 point. Note the axis order: X is the longitude, Y the latitude.</summary>
    public static Point From(double latitude, double longitude) =>
        Factory.CreatePoint(new Coordinate(longitude, latitude));
}
