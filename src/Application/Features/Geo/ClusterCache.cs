namespace Application.Features.Geo;

/// <summary>A post cluster as computed by PostGIS: the post nearest to the centroid, and the cluster size.</summary>
public sealed record ClusterCenter(int Id, double Latitude, double Longitude, int Count);

public sealed record ClusterDto(int Id, string Name, double Latitude, double Longitude, int Count);

/// <summary>Where the background refresh publishes the named clusters for <see cref="GetPostClusters"/>.</summary>
public static class ClusterCache
{
    public const string Key = "PostClusters";
    public const int ClusterCount = 10;
    public static readonly TimeSpan RefreshInterval = TimeSpan.FromMinutes(30);
}
