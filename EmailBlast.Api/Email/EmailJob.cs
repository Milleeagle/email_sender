namespace EmailBlast.Api.Email;

public class EmailJob
{
    public int Id { get; set; }
    public string To { get; set; } = string.Empty;
    public string? Subject { get; set; }
    public string? HtmlBody { get; set; }
    public string? TextBody { get; set; }
    public string? TemplateName { get; set; }
    public string? DataJson { get; set; }
    public string Provider { get; set; } = "smtp";
    public string Status { get; set; } = "Queued"; // Queued, Sending, Sent, Failed
    public int Attempts { get; set; } = 0;
    public string? LastError { get; set; }
    public string? ProviderResponseId { get; set; }
    public string? IdempotencyKey { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? AttachmentsJson { get; set; }
    public string? InlineImagesJson { get; set; }
}
