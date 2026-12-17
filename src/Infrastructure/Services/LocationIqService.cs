
using System.Globalization;
using Application.Common;
using Application.Common.DTOs;
using Application.Common.Interfaces;
using Application.Common.Options;
using Application.Geo.Queries.GetDefaultLocation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Text.Json;

namespace Infrastructure.Services;

public class LocationIqService(HttpClient httpClient, IOptions<LocationIqOptions> options) : ILocationIqService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    private readonly string _apiKey = options.Value.ApiKey;


    public async Task<Result<LocationIqResponse?>> ReverseGeocode(double lat, double lon)
    {
        try
        {
            var builder = new UriBuilder("https://us1.locationiq.com/v1/reverse");
            var query =
                $"key={_apiKey}&lat={lat.ToString(CultureInfo.InvariantCulture)}&lon={lon.ToString(CultureInfo.InvariantCulture)}&format=json";
            builder.Query = query;

            var response = await httpClient.GetAsync(builder.Uri);

            if (!response.IsSuccessStatusCode)
                return Result<LocationIqResponse?>.Failure($"API returned {response.StatusCode}");

            var json = await response.Content.ReadAsStringAsync();

            var result = JsonSerializer.Deserialize<LocationIqResponse>(json, JsonOptions);

            if (result == null)
                return Result<LocationIqResponse?>.Failure("Failed to parse response");

            return Result<LocationIqResponse?>.Success(result);
        }
        catch (HttpRequestException)
        {
            return Result<LocationIqResponse?>.Failure("Network error while calling LocationIQ");
        }
        catch (JsonException)
        {
            return Result<LocationIqResponse?>.Failure("Invalid JSON response from LocationIQ");
        }
        catch (Exception ex)
        {
            return Result<LocationIqResponse?>.Failure($"Unexpected error: {ex.Message}");
        }
    }

    public async Task<Result<string>> ReverseGeocodePlace(double lat, double lon)
    {
        var raw = await ReverseGeocode(lat, lon);

        if (!raw.IsSuccess || raw.Value == null)
            return Result<string>.Failure("Failed to reverse geocode");

        var address = raw.Value.Address;

        var place = address.City
            ?? address.Town
            ?? address.Village
            ?? address.State
            ?? raw.Value.Display_name;

        if (string.IsNullOrEmpty(place))
            return Result<string>.Failure("Failed to reverse geocode");

        return Result<string>.Success(place);
    }
}
