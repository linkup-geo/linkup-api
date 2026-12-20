using System.Threading.Channels;
using Application.Common.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services;

/// <summary>An in-memory outbox: emails still queued when the process stops are lost.</summary>
public sealed class EmailQueue(ILogger<EmailQueue> logger) : IEmailQueue
{
    private readonly Channel<EmailMessage> _channel = Channel.CreateBounded<EmailMessage>(100);

    public ChannelReader<EmailMessage> Reader => _channel.Reader;

    public void Enqueue(EmailMessage message)
    {
        if (!_channel.Writer.TryWrite(message))
            logger.LogError("Email queue is full; dropped \"{Subject}\" to {Recipient}", message.Subject, message.To);
    }
}

public sealed class EmailDispatcher(EmailQueue queue, IServiceScopeFactory scopeFactory, ILogger<EmailDispatcher> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var email in queue.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<IEmailSender>().SendAsync(email, stoppingToken);
                logger.LogInformation("Sent \"{Subject}\" to {Recipient}", email.Subject, email.To);
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Failed to send \"{Subject}\" to {Recipient}", email.Subject, email.To);
            }
        }
    }
}
