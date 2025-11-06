using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace EmailBlast.Api.Email;

public class SmtpEmailProvider : IEmailProvider
{
    private readonly SmtpSettings _settings;
    private readonly ILogger<SmtpEmailProvider> _logger;

    public SmtpEmailProvider(SmtpSettings settings, ILogger<SmtpEmailProvider> logger)
    {
        _settings = settings;
        _logger = logger;
    }

    public async Task<EmailSendResult> SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        try
        {
            var mimeMessage = new MimeMessage();
            mimeMessage.From.Add(new MailboxAddress(message.FromName, message.FromAddress));
            mimeMessage.To.Add(MailboxAddress.Parse(message.To));
            mimeMessage.Subject = message.Subject;

            var bodyBuilder = new BodyBuilder();

            if (!string.IsNullOrEmpty(message.TextBody))
            {
                bodyBuilder.TextBody = message.TextBody;
            }

            if (!string.IsNullOrEmpty(message.HtmlBody))
            {
                bodyBuilder.HtmlBody = message.HtmlBody;
            }

            // Add inline images
            foreach (var inlineImage in message.InlineImages)
            {
                var contentType = ContentType.Parse(inlineImage.ContentType);
                bodyBuilder.LinkedResources.Add(inlineImage.ContentId, inlineImage.Content, contentType);
            }

            // Add attachments
            foreach (var attachment in message.Attachments)
            {
                var contentType = ContentType.Parse(attachment.ContentType);
                bodyBuilder.Attachments.Add(attachment.FileName, attachment.Content, contentType);
            }

            mimeMessage.Body = bodyBuilder.ToMessageBody();

            using var client = new SmtpClient();

            await client.ConnectAsync(_settings.Host, _settings.Port,
                _settings.EnableSsl ? SecureSocketOptions.StartTls : SecureSocketOptions.None,
                cancellationToken);

            if (!string.IsNullOrEmpty(_settings.User) && !string.IsNullOrEmpty(_settings.Password))
            {
                await client.AuthenticateAsync(_settings.User, _settings.Password, cancellationToken);
            }

            var result = await client.SendAsync(mimeMessage, cancellationToken);
            await client.DisconnectAsync(true, cancellationToken);

            _logger.LogInformation("Email sent via SMTP to {To}, response: {Response}", message.To, result);

            return new EmailSendResult
            {
                Success = true,
                ProviderResponseId = result
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send email via SMTP to {To}", message.To);
            return new EmailSendResult
            {
                Success = false,
                ErrorMessage = ex.Message
            };
        }
    }
}
