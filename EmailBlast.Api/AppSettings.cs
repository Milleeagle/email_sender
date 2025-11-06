namespace EmailBlast.Api;

public class AppSettings
{
    public string[] ApiKeys { get; set; } = Array.Empty<string>();
    public EmailSettings Email { get; set; } = new();
    public SmtpSettings Smtp { get; set; } = new();
    public SendGridSettings SendGrid { get; set; } = new();
    public QueueSettings Queue { get; set; } = new();
    public RateLimitingSettings RateLimiting { get; set; } = new();
    public string[] AllowedOrigins { get; set; } = Array.Empty<string>();
    public string Database { get; set; } = "Data Source=emails.db";
    public bool EnableWebDemo { get; set; } = true;
    public long MaxAttachmentSizeBytes { get; set; } = 10 * 1024 * 1024; // 10MB
    public long MaxPayloadSizeBytes { get; set; } = 50 * 1024 * 1024; // 50MB
}

public class EmailSettings
{
    public string DefaultProvider { get; set; } = "smtp";
    public string FromAddress { get; set; } = "noreply@example.com";
    public string FromName { get; set; } = "EmailBlast";
}

public class SmtpSettings
{
    public string Host { get; set; } = "smtp.example.com";
    public int Port { get; set; } = 587;
    public string User { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public bool EnableSsl { get; set; } = true;
}

public class SendGridSettings
{
    public string ApiKey { get; set; } = string.Empty;
}

public class QueueSettings
{
    public int MaxConcurrency { get; set; } = 10;
    public int MaxRetries { get; set; } = 3;
    public int BaseRetryDelaySeconds { get; set; } = 5;
}

public class RateLimitingSettings
{
    public int PermitLimit { get; set; } = 60;
    public int WindowSeconds { get; set; } = 60;
}
