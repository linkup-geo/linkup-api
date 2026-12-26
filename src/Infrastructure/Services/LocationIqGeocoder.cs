using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Application.Common.Interfaces;
using Application.Common.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Infrastructure.Services;

/// <summary>LocationIQ reverse geocoding. The typed client's BaseAddress and Timeout are set where it is registered.</summary>
public sealed class LocationIqGeocoder(
    HttpClient httpClient,
    IOptions<LocationIqOptions> options,
    ILogger<LocationIqGeocoder> logger) : IGeocoder
{
    public async Task<string?> ReverseGeocodeAsync(double lat, double lon, CancellationToken ct)
    {
        var url = string.Create(CultureInfo.InvariantCulture,
            $"reverse?key={Uri.EscapeDataString(options.Value.ApiKey)}&lat={lat}&lon={lon}&format=json");

        try
        {
            using var answer = await httpClient.GetAsync(url, ct);
            // LocationIQ's way to say that nothing is there, such as at sea.
            if (answer.StatusCode == HttpStatusCode.NotFound) return null;

            var response = await answer.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<ReverseResponse>(ct);
            if (response is null) return null;

            var address = response.Address;
            return new[] { address?.City, address?.Town, address?.Village, address?.State, response.DisplayName }
                .FirstOrDefault(s => !string.IsNullOrWhiteSpace(s));
        }
        catch (Exception ex) when (ex is HttpRequestException or System.Text.Json.JsonException
                                   or OperationCanceledException && !ct.IsCancellationRequested)
        {
            // The request URL carries the API key, so log only the failure type and the coordinates.
            logger.LogWarning("LocationIQ reverse geocoding of ({Lat}, {Lon}) failed: {Error}", lat, lon, ex.GetType().Name);
            return null;
        }
    }

    private sealed record ReverseResponse(
        [property: JsonPropertyName("display_name")] string? DisplayName,
        ReverseAddress? Address);

    private sealed record ReverseAddress(string? City, string? Town, string? Village, string? State);
}
