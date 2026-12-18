using Application.Common.Results;
using Mediator;
using Microsoft.Extensions.Caching.Memory;

namespace Application.Features.Geo;

public sealed record GetPostClustersQuery : IRequest<Result<List<ClusterDto>>>;

/// <summary>Reads the clusters prepared by the background refresh; empty until the first refresh finishes.</summary>
public sealed class GetPostClustersHandler(IMemoryCache cache)
    : IRequestHandler<GetPostClustersQuery, Result<List<ClusterDto>>>
{
    public ValueTask<Result<List<ClusterDto>>> Handle(GetPostClustersQuery request, CancellationToken ct)
    {
        var clusters = cache.TryGetValue(ClusterCache.Key, out List<ClusterDto>? cached) && cached is not null
            ? cached
            : [];
        return ValueTask.FromResult<Result<List<ClusterDto>>>(clusters);
    }
}
