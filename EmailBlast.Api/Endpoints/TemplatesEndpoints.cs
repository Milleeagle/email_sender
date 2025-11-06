using EmailBlast.Api.Data;
using EmailBlast.Api.Email;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EmailBlast.Api.Endpoints;

public static class TemplatesEndpoints
{
    public static void MapTemplatesEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/templates")
            .RequireAuthorization()
            .WithTags("Templates");

        group.MapPost("/", CreateTemplate)
            .WithName("CreateTemplate");

        group.MapGet("/", GetTemplates)
            .WithName("GetTemplates");

        group.MapGet("/{id}", GetTemplate)
            .WithName("GetTemplate");

        group.MapPut("/{id}", UpdateTemplate)
            .WithName("UpdateTemplate");

        group.MapDelete("/{id}", DeleteTemplate)
            .WithName("DeleteTemplate");
    }

    private static async Task<IResult> CreateTemplate(
        [FromBody] CreateTemplateRequest request,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var existing = await dbContext.EmailTemplates
            .FirstOrDefaultAsync(t => t.Name == request.Name, cancellationToken);

        if (existing != null)
        {
            return Results.Conflict(new { error = $"Template with name '{request.Name}' already exists" });
        }

        var template = new EmailTemplate
        {
            Name = request.Name,
            Type = request.Type ?? "Template",
            Subject = request.Subject,
            HtmlBody = request.HtmlBody,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        dbContext.EmailTemplates.Add(template);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Results.Created($"/api/templates/{template.Id}", template);
    }

    private static async Task<IResult> GetTemplates(
        AppDbContext dbContext,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? type = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.EmailTemplates.AsQueryable();

        if (!string.IsNullOrEmpty(type))
        {
            query = query.Where(t => t.Type == type);
        }

        var total = await query.CountAsync(cancellationToken);
        var templates = await query
            .OrderByDescending(t => t.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return Results.Ok(new
        {
            data = templates,
            page,
            pageSize,
            total,
            totalPages = (int)Math.Ceiling(total / (double)pageSize)
        });
    }

    private static async Task<IResult> GetTemplate(
        int id,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var template = await dbContext.EmailTemplates.FindAsync(new object[] { id }, cancellationToken);
        return template == null ? Results.NotFound() : Results.Ok(template);
    }

    private static async Task<IResult> UpdateTemplate(
        int id,
        [FromBody] UpdateTemplateRequest request,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var template = await dbContext.EmailTemplates.FindAsync(new object[] { id }, cancellationToken);
        if (template == null)
        {
            return Results.NotFound();
        }

        if (!string.IsNullOrEmpty(request.Name) && request.Name != template.Name)
        {
            var existing = await dbContext.EmailTemplates
                .FirstOrDefaultAsync(t => t.Name == request.Name && t.Id != id, cancellationToken);

            if (existing != null)
            {
                return Results.Conflict(new { error = $"Template with name '{request.Name}' already exists" });
            }

            template.Name = request.Name;
        }

        if (request.Subject != null)
        {
            template.Subject = request.Subject;
        }

        if (request.HtmlBody != null)
        {
            template.HtmlBody = request.HtmlBody;
        }

        if (request.Type != null)
        {
            template.Type = request.Type;
        }

        template.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        return Results.Ok(template);
    }

    private static async Task<IResult> DeleteTemplate(
        int id,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var template = await dbContext.EmailTemplates.FindAsync(new object[] { id }, cancellationToken);
        if (template == null)
        {
            return Results.NotFound();
        }

        dbContext.EmailTemplates.Remove(template);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Results.NoContent();
    }
}

public record CreateTemplateRequest(string Name, string HtmlBody, string? Subject = null, string? Type = "Template");
public record UpdateTemplateRequest(string? Name = null, string? HtmlBody = null, string? Subject = null, string? Type = null);
