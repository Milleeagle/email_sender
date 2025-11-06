using EmailBlast.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace EmailBlast.Api.Endpoints;

public static class HealthEndpoints
{
    public static void MapHealthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/health", Health)
            .WithName("Health")
            .WithTags("Health")
            .AllowAnonymous();

        app.MapGet("/health/ready", HealthReady)
            .WithName("HealthReady")
            .WithTags("Health")
            .AllowAnonymous();
    }

    private static IResult Health()
    {
        return Results.Ok(new
        {
            status = "healthy",
            timestamp = DateTime.UtcNow
        });
    }

    private static async Task<IResult> HealthReady(AppDbContext dbContext, CancellationToken cancellationToken)
    {
        try
        {
            // Check database connectivity
            await dbContext.Database.CanConnectAsync(cancellationToken);

            return Results.Ok(new
            {
                status = "ready",
                timestamp = DateTime.UtcNow,
                checks = new
                {
                    database = "ok"
                }
            });
        }
        catch (Exception ex)
        {
            return Results.Json(new
            {
                status = "not ready",
                timestamp = DateTime.UtcNow,
                error = ex.Message
            }, statusCode: 503);
        }
    }

}
