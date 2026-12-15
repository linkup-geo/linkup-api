namespace Application.Features.Geo;

/// <summary>An author with <paramref name="SameLocations"/> posts near the posts of the user asking.</summary>
public sealed record NearbyAuthor(string UserId, int SameLocations);
