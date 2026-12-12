using ECommerce.Application.Common.Models;
using ECommerce.Application.Interfaces;
using ECommerce.Application.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ECommerce.Infrastructure.Email;

public class EmailSenderService : BackgroundService
{
    private static readonly TimeSpan[] RetryDelays = { TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(10) };

    private readonly EmailQueue _queue;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<EmailSenderService> _logger;

    public EmailSenderService(
        EmailQueue queue, IServiceScopeFactory scopeFactory, ILogger<EmailSenderService> logger)
    {
        _queue = queue;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        
        await foreach (var message in _queue.Reader.ReadAllAsync(stoppingToken))
        {
            await SendWithRetryAsync(message, stoppingToken);
            await Task.Delay(TimeSpan.FromSeconds(1.2), stoppingToken);   
        }
    }

    private async Task SendWithRetryAsync(EmailMessage message, CancellationToken ct)
    {
        for (var attempt = 0; attempt <= RetryDelays.Length; attempt++)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var sender = scope.ServiceProvider.GetRequiredService<IEmailService>();
                await sender.SendAsync(message.To, message.Subject, message.HtmlBody, ct);
                return;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                if (attempt == RetryDelays.Length)
                {
                    _logger.LogError(ex,
                        "Failed to send email '{Subject}' after {Attempts} attempts.",
                        message.Subject, attempt + 1);
                    return;
                }

                _logger.LogWarning(ex,
                    "Sending email '{Subject}' failed (attempt {Attempt}). Retrying.",
                    message.Subject, attempt + 1);

                await Task.Delay(RetryDelays[attempt], ct);
            }
        }
    }
}