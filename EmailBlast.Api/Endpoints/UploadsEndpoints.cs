using EmailBlast.Api.Data;
using EmailBlast.Api.Email;
using Microsoft.AspNetCore.Mvc;

namespace EmailBlast.Api.Endpoints;

public static class UploadsEndpoints
{
    public static void MapUploadsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/uploads")
            .RequireAuthorization()
            .WithTags("Uploads");

        group.MapPost("/inline", UploadInlineImage)
            .WithName("UploadInlineImage")
            .DisableAntiforgery();
    }

    private static async Task<IResult> UploadInlineImage(
        HttpContext httpContext,
        AppDbContext dbContext,
        AppSettings appSettings,
        CancellationToken cancellationToken)
    {
        var form = await httpContext.Request.ReadFormAsync(cancellationToken);
        var files = form.Files;

        if (files.Count == 0)
        {
            return Results.BadRequest(new { error = "No files uploaded" });
        }

        var results = new List<object>();

        foreach (var file in files)
        {
            if (file.Length > appSettings.MaxAttachmentSizeBytes)
            {
                return Results.BadRequest(new { error = $"File {file.FileName} exceeds maximum size" });
            }

            if (!file.ContentType.StartsWith("image/"))
            {
                return Results.BadRequest(new { error = $"File {file.FileName} is not an image" });
            }

            using var ms = new MemoryStream();
            await file.CopyToAsync(ms, cancellationToken);
            var content = ms.ToArray();

            var contentId = Guid.NewGuid().ToString("N");

            var record = new AttachmentRecord
            {
                ContentId = contentId,
                FileName = file.FileName,
                ContentType = file.ContentType,
                Content = content,
                CreatedAt = DateTime.UtcNow
            };

            dbContext.AttachmentRecords.Add(record);
            await dbContext.SaveChangesAsync(cancellationToken);

            results.Add(new
            {
                contentId,
                fileName = file.FileName,
                contentType = file.ContentType,
                size = content.Length,
                usage = $"<img src=\"cid:{contentId}\" alt=\"{file.FileName}\" />",
                base64 = Convert.ToBase64String(content)
            });
        }

        return Results.Ok(new { images = results });
    }
}
