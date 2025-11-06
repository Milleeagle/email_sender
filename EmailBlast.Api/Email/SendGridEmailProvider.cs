using SendGrid;
using SendGrid.Helpers.Mail;

namespace EmailBlast.Api.Email;

public class SendGridEmailProvider : IEmailProvider
{
    private readonly SendGridSettings _settings;
    private readonly ILogger<SendGridEmailProvider> _logger;

    public SendGridEmailProvider(SendGridSettings settings, ILogger<SendGridEmailProvider> logger)
    {
        _settings = settings;
        _logger = logger;
    }

    public async Task<EmailSendResult> SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        try
        {
            var client = new SendGridClient(_settings.ApiKey);
            var from = new EmailAddress(message.FromAddress, message.FromName);
            var to = new EmailAddress(message.To);

            var msg = new SendGridMessage
            {
                From = from,
                Subject = message.Subject
            };

            msg.AddTo(to);

            if (!string.IsNullOrEmpty(message.TextBody))
            {
                msg.PlainTextContent = message.TextBody;
            }

            if (!string.IsNullOrEmpty(message.HtmlBody))
            {
                msg.HtmlContent = message.HtmlBody;
            }

            // Add inline images
            foreach (var inlineImage in message.InlineImages)
            {
                var base64Content = Convert.ToBase64String(inlineImage.Content);
                msg.AddAttachment(inlineImage.ContentId, base64Content, inlineImage.ContentType, "inline", inlineImage.ContentId);
            }

            // Add attachments
            foreach (var attachment in message.Attachments)
            {
                var base64Content = Convert.ToBase64String(attachment.Content);
                msg.AddAttachment(attachment.FileName, base64Content, attachment.ContentType);
            }

            var response = await client.SendEmailAsync(msg, cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                var messageId = response.Headers.GetValues("X-Message-Id").FirstOrDefault();
                _logger.LogInformation("Email sent via SendGrid to {To}, MessageId: {MessageId}", message.To, messageId);

                return new EmailSendResult
                {
                    Success = true,
                    ProviderResponseId = messageId
                };
            }
            else
            {
                var body = await response.Body.ReadAsStringAsync(cancellationToken);
                _logger.LogError("SendGrid failed with status {StatusCode}: {Body}", response.StatusCode, body);

                return new EmailSendResult
                {
                    Success = false,
                    ErrorMessage = $"SendGrid returned {response.StatusCode}: {body}"
                };
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send email via SendGrid to {To}", message.To);
            return new EmailSendResult
            {
                Success = false,
                ErrorMessage = ex.Message
            };
        }
    }
}
