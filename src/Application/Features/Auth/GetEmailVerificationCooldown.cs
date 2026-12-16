using Application.Common.Interfaces;
using Application.Common.Options;
using Application.Common.Results;
using Domain.Enums;
using Mediator;
using Microsoft.Extensions.Options;

namespace Application.Features.Auth;

public class GetEmailVerificationCooldownQuery : IRequest<Result<int>>;

public class GetEmailVerificationCooldownQueryHandler(
    ICurrentUser currentUser, IApplicationDbContext db, IOptions<JwtOptions> jwt, TimeProvider time)
    : IRequestHandler<GetEmailVerificationCooldownQuery, Result<int>>
{
    public async ValueTask<Result<int>> Handle(GetEmailVerificationCooldownQuery request, CancellationToken ct)
    {
        var userId = currentUser.Id;
        if (userId is null)
            return AuthErrors.Unauthorized;

        return await VerificationTokens.CooldownRemainingSecondsAsync(
            db, jwt.Value, time, userId, VerificationTokenType.EmailVerification, ct);
    }
}
