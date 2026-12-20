using Application.Common.Behaviors;
using FluentValidation;
using Mediator;

namespace Tests.Application.Common;

public class ValidationBehaviorTests
{
    public sealed record Ping(string Name) : IRequest<string>;

    private sealed class PingValidator : AbstractValidator<Ping>
    {
        public PingValidator() => RuleFor(x => x.Name).NotEmpty();
    }

    [Fact]
    public async Task Handle_CallsNext_WhenThereAreNoValidators()
    {
        var behavior = new ValidationBehavior<Ping, string>([]);

        var result = await behavior.Handle(new Ping(""), (_, _) => ValueTask.FromResult("ok"), default);

        Assert.Equal("ok", result);
    }

    [Fact]
    public async Task Handle_CallsNext_WhenValid()
    {
        var behavior = new ValidationBehavior<Ping, string>([new PingValidator()]);

        var result = await behavior.Handle(new Ping("x"), (_, _) => ValueTask.FromResult("ok"), default);

        Assert.Equal("ok", result);
    }

    [Fact]
    public async Task Handle_Throws_AndSkipsNext_WhenInvalid()
    {
        var behavior = new ValidationBehavior<Ping, string>([new PingValidator()]);
        var nextCalled = false;

        await Assert.ThrowsAsync<global::Application.Common.Exceptions.ValidationException>(async () =>
            await behavior.Handle(new Ping(""), (_, _) =>
            {
                nextCalled = true;
                return ValueTask.FromResult("ok");
            }, default));

        Assert.False(nextCalled);
    }
}
