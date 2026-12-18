namespace Application.Common.Interfaces;

/// <summary>Reverse geocoding provider (external system).</summary>
public interface IGeocoder
{
    /// <summary>The name of the place at the coordinates, or null when it can't be resolved. Failures are logged by the adapter.</summary>
    Task<string?> ReverseGeocodeAsync(double lat, double lon, CancellationToken ct);
}
