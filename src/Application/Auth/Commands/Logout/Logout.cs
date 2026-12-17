using Application.Common;
using Application.Common.Interfaces;
using Mediator;

namespace Application.Auth.Commands.Logout;

public record LogoutCommand(string RefreshToken) : IRequest<Result>;

public class LogoutCommandHandler(IAccountService accountService)
    : IRequestHandler<LogoutCommand, Result>
{
    public async ValueTask<Result> Handle(LogoutCommand request, CancellationToken ct)
    {

        return await accountService.LogoutAsync(request.RefreshToken);
    }
}