using System.Text.Json;
using System.Text.RegularExpressions;
using EmailBlast.Api.Email.Rendering;
using EmailBlast.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace EmailBlast.Api.Email;

public class EmailComposer
{
    private readonly TemplateRenderer _renderer;
    private readonly AppDbContext _dbContext;
    private readonly EmailSettings _settings;
    private readonly ILogger<EmailComposer> _logger;

    public EmailComposer(
        TemplateRenderer renderer,
        AppDbContext dbContext,
        EmailSettings settings,
        ILogger<EmailComposer> logger)
    {
        _renderer = renderer;
        _dbContext = dbContext;
        _settings = settings;
        _logger = logger;
    }

    public async Task<EmailMessage> ComposeAsync(EmailJob job, CancellationToken cancellationToken = default)
    {
        var message = new EmailMessage
        {
            To = job.To,
            FromAddress = _settings.FromAddress,
            FromName = _settings.FromName
        };

        object? data = null;
        if (!string.IsNullOrEmpty(job.DataJson))
        {
            data = JsonSerializer.Deserialize<Dictionary<string, object>>(job.DataJson);
        }

        // Load template if specified
        EmailTemplate? template = null;
        if (!string.IsNullOrEmpty(job.TemplateName))
        {
            template = await _dbContext.EmailTemplates
                .FirstOrDefaultAsync(t => t.Name == job.TemplateName && t.Type == "Template", cancellationToken);

            if (template == null)
            {
                throw new InvalidOperationException($"Template '{job.TemplateName}' not found");
            }
        }

        // Load partials
        var partials = await _dbContext.EmailTemplates
            .Where(t => t.Type == "Partial")
            .ToDictionaryAsync(t => t.Name, t => t.HtmlBody, cancellationToken);

        // Render subject
        if (template != null && !string.IsNullOrEmpty(template.Subject))
        {
            message.Subject = data != null
                ? _renderer.Render(template.Subject, data, partials)
                : template.Subject;
        }
        else if (!string.IsNullOrEmpty(job.Subject))
        {
            message.Subject = data != null
                ? _renderer.Render(job.Subject, data, partials)
                : job.Subject;
        }

        // Render HTML body
        if (template != null)
        {
            message.HtmlBody = data != null
                ? await _renderer.RenderAsync(template.HtmlBody, data, partials)
                : template.HtmlBody;
        }
        else if (!string.IsNullOrEmpty(job.HtmlBody))
        {
            message.HtmlBody = data != null
                ? await _renderer.RenderAsync(job.HtmlBody, data, partials)
                : job.HtmlBody;
        }

        // Sanitize HTML
        if (!string.IsNullOrEmpty(message.HtmlBody))
        {
            message.HtmlBody = SanitizeHtml(message.HtmlBody);
        }

        // Set text body
        if (!string.IsNullOrEmpty(job.TextBody))
        {
            message.TextBody = data != null
                ? _renderer.Render(job.TextBody, data, partials)
                : job.TextBody;
        }

        // Parse attachments
        if (!string.IsNullOrEmpty(job.AttachmentsJson))
        {
            var attachments = JsonSerializer.Deserialize<List<AttachmentDto>>(job.AttachmentsJson);
            if (attachments != null)
            {
                foreach (var att in attachments)
                {
                    message.Attachments.Add(new EmailAttachment
                    {
                        FileName = att.FileName,
                        Content = Convert.FromBase64String(att.ContentBase64),
                        ContentType = att.ContentType ?? "application/octet-stream"
                    });
                }
            }
        }

        // Parse inline images
        if (!string.IsNullOrEmpty(job.InlineImagesJson))
        {
            var images = JsonSerializer.Deserialize<List<InlineImageDto>>(job.InlineImagesJson);
            if (images != null)
            {
                foreach (var img in images)
                {
                    message.InlineImages.Add(new InlineImage
                    {
                        ContentId = img.ContentId,
                        Content = Convert.FromBase64String(img.ContentBase64),
                        ContentType = img.ContentType ?? "image/png"
                    });
                }
            }
        }

        return message;
    }

    private string SanitizeHtml(string html)
    {
        // Basic sanitization - remove script tags and potentially dangerous attributes
        // In production, consider using a library like HtmlSanitizer
        html = Regex.Replace(html, @"<script[^>]*>.*?</script>", "", RegexOptions.IgnoreCase | RegexOptions.Singleline);
        html = Regex.Replace(html, @"\son\w+\s*=", " data-removed=", RegexOptions.IgnoreCase);
        return html;
    }
}

public class AttachmentDto
{
    public string FileName { get; set; } = string.Empty;
    public string ContentBase64 { get; set; } = string.Empty;
    public string? ContentType { get; set; }
}

public class InlineImageDto
{
    public string ContentId { get; set; } = string.Empty;
    public string ContentBase64 { get; set; } = string.Empty;
    public string? ContentType { get; set; }
}
