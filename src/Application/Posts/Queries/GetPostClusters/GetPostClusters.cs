using Application.Common;
using Application.Common.DTOs;
using Application.Common.Interfaces;
using Domain.Enums;
using Mediator;

namespace Application.Posts.Queries.GetPostClusters;


public class GetPostClustersQuery : IRequest<Result<List<ClusterDto>>>
{
}

public class GetPostClustersQueryHandler(IGeoService geoService)
    : IRequestHandler<GetPostClustersQuery, Result<List<ClusterDto>>>
{
    public async ValueTask<Result<List<ClusterDto>>> Handle(GetPostClustersQuery request, CancellationToken ct)
    {
        return await geoService.GetPostClustersAsync(ct);
    }
}
