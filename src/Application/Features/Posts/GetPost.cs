using Application.Common.Interfaces;
using Application.Common.Results;
using FluentValidation;
using Mediator;

namespace Application.Features.Posts;

public sealed record GetPostQuery(string PostId) : IRequest<Result<PostDto>>;

public sealed class GetPostValidator : AbstractValidator<GetPostQuery>
{
    public GetPostValidator() => RuleFor(x => x.PostId).NotEmpty();
}

public sealed class GetPostHandler(IApplicationDbContext db, ICurrentUserService currentUser)
    : IRequestHandler<GetPostQuery, Result<PostDto>>
{
    public async ValueTask<Result<PostDto>> Handle(GetPostQuery request, CancellationToken ct)
    {
        var posts = await db.Posts
            .Where(p => p.Id == request.PostId)
            .ToPostDtosAsync(db, currentUser.Id, ct);

        if (posts.Count == 0)
            return PostErrors.NotFound;

        return posts[0];
    }
}
