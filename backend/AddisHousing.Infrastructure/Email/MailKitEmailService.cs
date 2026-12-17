using AddisHousing.Application.Interfaces;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MimeKit;

namespace AddisHousing.Infrastructure.Email;

public class MailKitEmailService : IEmailService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<MailKitEmailService> _logger;

    public MailKitEmailService(IConfiguration configuration, ILogger<MailKitEmailService> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task SendEmailAsync(string toEmail, string subject, string body, CancellationToken cancellationToken = default)
    {
        var smtpHost = _configuration["Email:SmtpHost"];
        if (string.IsNullOrWhiteSpace(smtpHost))
        {
            // Never log OTP or secret values; log only recipient and subject in dev mode.
            _logger.LogInformation("SMTP not configured. Simulated email to {Recipient} | Subject: {Subject}", toEmail, subject);
            return;
        }

        var smtpPort = int.TryParse(_configuration["Email:SmtpPort"], out var port) ? port : 587;
        var senderEmail = _configuration["Email:SenderEmail"] ?? "noreply@addishousing.local";
        var senderPassword = _configuration["Email:SenderPassword"] ?? string.Empty;
        var enableSsl = !bool.TryParse(_configuration["Email:EnableSsl"], out var ssl) || ssl;

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress("Addis Housing", senderEmail));
        message.To.Add(MailboxAddress.Parse(toEmail));
        message.Subject = subject;
        message.Body = new TextPart("plain") { Text = body };

        using var client = new SmtpClient();
        await client.ConnectAsync(
            smtpHost,
            smtpPort,
            enableSsl ? SecureSocketOptions.StartTlsWhenAvailable : SecureSocketOptions.None,
            cancellationToken);

        if (!string.IsNullOrWhiteSpace(senderPassword))
        {
            await client.AuthenticateAsync(senderEmail, senderPassword, cancellationToken);
        }

        await client.SendAsync(message, cancellationToken);
        await client.DisconnectAsync(true, cancellationToken);
    }
}
