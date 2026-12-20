using Application.Common.Interfaces;
using Application.Common.Options;
using Infrastructure.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace Tests.Infrastructure.Services;

public class TokenServiceTests
{
    private readonly TokenService _tokens = new(Options.Create(new JwtOptions()), TimeProvider.System);

    [Fact]
    public void RefreshTokens_AreRandom_AndStoredAsSha256()
    {
        var token = _tokens.GenerateRefreshToken();

        Assert.Equal(86, token.Length); // 64 bytes, base64url without padding
        Assert.NotEqual(token, _tokens.GenerateRefreshToken());
        Assert.Equal("BA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD", _tokens.HashRefreshToken("abc"));
    }
}

public class EmailDispatcherTests
{
    [Fact]
    public async Task KeepsSending_AfterAFailure()
    {
        var second = new TaskCompletionSource();
        var sender = new Mock<IEmailSender>();
        sender.Setup(s => s.SendAsync(It.Is<EmailMessage>(m => m.To == "first"), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new IOException("SMTP is down"));
        sender.Setup(s => s.SendAsync(It.Is<EmailMessage>(m => m.To == "second"), It.IsAny<CancellationToken>()))
            .Callback(second.SetResult)
            .Returns(Task.CompletedTask);

        await using var provider = new ServiceCollection().AddSingleton(sender.Object).BuildServiceProvider();
        var queue = new EmailQueue(NullLogger<EmailQueue>.Instance);
        using var dispatcher = new EmailDispatcher(
            queue, provider.GetRequiredService<IServiceScopeFactory>(), NullLogger<EmailDispatcher>.Instance);

        await dispatcher.StartAsync(default);
        queue.Enqueue(new EmailMessage("first", "s", "t", "m", "u", "a"));
        queue.Enqueue(new EmailMessage("second", "s", "t", "m", "u", "a"));

        await second.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await dispatcher.StopAsync(default);
    }
}
