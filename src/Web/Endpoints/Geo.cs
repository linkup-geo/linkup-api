using Application.Geo.Queries.GetDefaultLocation;
using Application.Geo.Queries.ReverseGeocode;
using Mediator;
using Microsoft.AspNetCore.Mvc;
using Web.Infrastructure;

namespace Web.Endpoints;

public class Geo : EndpointGroupBase
{
    public override void Map(WebApplication app)
    {
        app.MapGroup(this)
            .MapGet(ReverseGeocode, "reverse")
            .MapGet(GetDefaultLocation, "default");
    }


    public async Task<IResult> ReverseGeocode(ISender sender, [FromQuery] double lat, [FromQuery] double lon)
    {
        var result = await sender.Send(new ReverseGeocodeQuery
        {
            Lat = lat,
            Lon = lon
        });

        return result.IsSuccess ? Results.Ok(result.Value) : Results.BadRequest(result.Error);
    }

    public async Task<IResult> GetDefaultLocation(ISender sender)
    {
        var result = await sender.Send(new GetDefaultLocationQuery());

        return result.IsSuccess ? Results.Ok(result.Value) : Results.BadRequest(result.Error);
    }
}
