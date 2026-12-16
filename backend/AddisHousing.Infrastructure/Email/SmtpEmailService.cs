using System.Net;
using System.Net.Mail;
using AddisHousing.Application.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace AddisHousing.Infrastructure.Email;

public class SmtpEmailService : IEmailService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<SmtpEmailService> _logger;

    public SmtpEmailService(IConfiguration configuration, ILogger<SmtpEmailService> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task SendEmailAsync(string toEmail, string subject, string body, CancellationToken cancellationToken = default)
    {
        var smtpHost = _configuration["Email:SmtpHost"];
        if (string.IsNullOrWhiteSpace(smtpHost))
        {
            _logger.LogInformation(
                "SMTP is not configured. Simulated email to {Recipient} | Subject: {Subject} | Body: {Body}",
                toEmail,
                subject,
                body);
            return;
        }

        var smtpPort = int.TryParse(_configuration["Email:SmtpPort"], out var port) ? port : 587;
        var senderEmail = _configuration["Email:SenderEmail"] ?? "noreply@addishousing.local";
        var senderPassword = _configuration["Email:SenderPassword"] ?? string.Empty;
        var enableSsl = !bool.TryParse(_configuration["Email:EnableSsl"], out var ssl) || ssl;

        using var client = new SmtpClient(smtpHost, smtpPort)
        {
            EnableSsl = enableSsl,
            Credentials = string.IsNullOrWhiteSpace(senderPassword)
                ? CredentialCache.DefaultNetworkCredentials
                : new NetworkCredential(senderEmail, senderPassword)
        };

        using var message = new MailMessage(senderEmail, toEmail, subject, body);
        await client.SendMailAsync(message, cancellationToken);
    }
}
