using System.Globalization;
using System.Text;
using System.Text.Json;
using CsvHelper;
using CsvHelper.Configuration;
using EmailBlast.Api.Data;
using EmailBlast.Api.Email;
using EmailBlast.Api.Queue;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EmailBlast.Api.Endpoints;

public static class SendEndpoints
{
    public static void MapSendEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/send")
            .RequireAuthorization()
            .WithTags("Send");

        group.MapPost("/", SendSingle)
            .WithName("SendSingle");

        group.MapPost("/batch", SendBatch)
            .WithName("SendBatch")
            .DisableAntiforgery();

        group.MapGet("/jobs/{id}", GetJob)
            .WithName("GetJob");
    }

    private static async Task<IResult> SendSingle(
        [FromBody] SendEmailRequest request,
        AppDbContext dbContext,
        EmailQueue queue,
        AppSettings appSettings,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        // Check idempotency
        if (!string.IsNullOrEmpty(request.IdempotencyKey))
        {
            var existing = await dbContext.EmailJobs
                .FirstOrDefaultAsync(j => j.IdempotencyKey == request.IdempotencyKey, cancellationToken);

            if (existing != null)
            {
                return Results.Ok(new { jobId = existing.Id, status = existing.Status, message = "Duplicate request (idempotent)" });
            }
        }

        var job = new EmailJob
        {
            To = request.To,
            Subject = request.Subject,
            HtmlBody = request.Html,
            TextBody = request.Text,
            TemplateName = request.TemplateName,
            DataJson = request.Data != null ? JsonSerializer.Serialize(request.Data) : null,
            Provider = request.Provider ?? appSettings.Email.DefaultProvider,
            Status = "Queued",
            IdempotencyKey = request.IdempotencyKey,
            AttachmentsJson = request.Attachments != null && request.Attachments.Count > 0
                ? JsonSerializer.Serialize(request.Attachments)
                : null,
            InlineImagesJson = request.InlineImages != null && request.InlineImages.Count > 0
                ? JsonSerializer.Serialize(request.InlineImages)
                : null,
            CreatedAt = DateTime.UtcNow
        };

        dbContext.EmailJobs.Add(job);
        await dbContext.SaveChangesAsync(cancellationToken);

        await queue.EnqueueAsync(job.Id, cancellationToken);

        return Results.Ok(new { jobId = job.Id, status = job.Status });
    }

    private static async Task<IResult> SendBatch(
        HttpContext httpContext,
        AppDbContext dbContext,
        EmailQueue queue,
        AppSettings appSettings,
        CancellationToken cancellationToken)
    {
        var contentType = httpContext.Request.ContentType ?? "";

        if (contentType.Contains("application/json"))
        {
            var request = await httpContext.Request.ReadFromJsonAsync<SendBatchRequest>(cancellationToken);
            if (request == null)
            {
                return Results.BadRequest(new { error = "Invalid JSON payload" });
            }

            var jobIds = new List<int>();

            foreach (var item in request.Items)
            {
                var job = new EmailJob
                {
                    To = item.To,
                    Subject = item.Subject,
                    HtmlBody = item.Html,
                    TextBody = item.Text,
                    TemplateName = item.TemplateName ?? request.TemplateName,
                    DataJson = item.Data != null ? JsonSerializer.Serialize(item.Data) : null,
                    Provider = request.Provider ?? appSettings.Email.DefaultProvider,
                    Status = "Queued",
                    CreatedAt = DateTime.UtcNow
                };

                dbContext.EmailJobs.Add(job);
                await dbContext.SaveChangesAsync(cancellationToken);
                jobIds.Add(job.Id);

                await queue.EnqueueAsync(job.Id, cancellationToken);
            }

            return Results.Ok(new { jobIds, count = jobIds.Count });
        }
        else if (contentType.Contains("multipart/form-data"))
        {
            var form = await httpContext.Request.ReadFormAsync(cancellationToken);
            var file = form.Files.GetFile("file");

            if (file == null)
            {
                return Results.BadRequest(new { error = "No file uploaded" });
            }

            var templateName = form["templateName"].ToString();
            var provider = form["provider"].ToString();
            var defaultSubject = form["subject"].ToString();

            if (string.IsNullOrEmpty(templateName))
            {
                return Results.BadRequest(new { error = "templateName is required" });
            }

            var jobIds = new List<int>();

            using var reader = new StreamReader(file.OpenReadStream());
            using var csv = new CsvReader(reader, new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                HasHeaderRecord = true
            });

            await csv.ReadAsync();
            csv.ReadHeader();
            var headers = csv.HeaderRecord;

            if (headers == null || !headers.Contains("to"))
            {
                return Results.BadRequest(new { error = "CSV must contain 'to' column" });
            }

            while (await csv.ReadAsync())
            {
                var to = csv.GetField("to");
                if (string.IsNullOrEmpty(to))
                {
                    continue;
                }

                var data = new Dictionary<string, object>();
                foreach (var header in headers)
                {
                    if (header != "to")
                    {
                        data[header] = csv.GetField(header) ?? "";
                    }
                }

                var job = new EmailJob
                {
                    To = to,
                    Subject = defaultSubject,
                    TemplateName = templateName,
                    DataJson = JsonSerializer.Serialize(data),
                    Provider = string.IsNullOrEmpty(provider) ? appSettings.Email.DefaultProvider : provider,
                    Status = "Queued",
                    CreatedAt = DateTime.UtcNow
                };

                dbContext.EmailJobs.Add(job);
                await dbContext.SaveChangesAsync(cancellationToken);
                jobIds.Add(job.Id);

                await queue.EnqueueAsync(job.Id, cancellationToken);
            }

            return Results.Ok(new { jobIds, count = jobIds.Count });
        }

        return Results.BadRequest(new { error = "Unsupported content type" });
    }

    private static async Task<IResult> GetJob(
        int id,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var job = await dbContext.EmailJobs.FindAsync(new object[] { id }, cancellationToken);
        if (job == null)
        {
            return Results.NotFound();
        }

        return Results.Ok(new
        {
            job.Id,
            job.To,
            job.Status,
            job.Attempts,
            job.LastError,
            job.ProviderResponseId,
            job.CreatedAt,
            job.StartedAt,
            job.CompletedAt
        });
    }
}

public record SendEmailRequest(
    string To,
    string? Subject = null,
    string? Html = null,
    string? Text = null,
    string? TemplateName = null,
    Dictionary<string, object>? Data = null,
    string? Provider = null,
    string? IdempotencyKey = null,
    List<AttachmentDto>? Attachments = null,
    List<InlineImageDto>? InlineImages = null
);

public record SendBatchRequest(
    List<BatchEmailItem> Items,
    string? TemplateName = null,
    string? Provider = null,
    int Concurrency = 10
);

public record BatchEmailItem(
    string To,
    string? Subject = null,
    string? Html = null,
    string? Text = null,
    string? TemplateName = null,
    Dictionary<string, object>? Data = null
);
