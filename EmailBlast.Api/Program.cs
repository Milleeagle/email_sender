using EmailBlast.Api;
using EmailBlast.Api.Auth;
using EmailBlast.Api.Data;
using EmailBlast.Api.Email;
using EmailBlast.Api.Email.Rendering;
using EmailBlast.Api.Endpoints;
using EmailBlast.Api.Queue;
using EmailBlast.Api.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// Configuration
var appSettings = new AppSettings();
builder.Configuration.GetSection("AppSettings").Bind(appSettings);

// Allow environment variable override for API key
var apiKeyEnv = Environment.GetEnvironmentVariable("EMAILBLAST__API_KEY");
if (!string.IsNullOrEmpty(apiKeyEnv))
{
    appSettings.ApiKeys = new[] { apiKeyEnv };
}

builder.Services.AddSingleton(appSettings);
builder.Services.AddSingleton(appSettings.Email);
builder.Services.AddSingleton(appSettings.Smtp);
builder.Services.AddSingleton(appSettings.SendGrid);
builder.Services.AddSingleton(appSettings.Queue);
builder.Services.AddSingleton(appSettings.RateLimiting);

// Database
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(appSettings.Database));

// Email services
builder.Services.AddScoped<TemplateRenderer>();
builder.Services.AddScoped<EmailComposer>();
builder.Services.AddScoped<SmtpEmailProvider>();
builder.Services.AddScoped<SendGridEmailProvider>();

// Queue
builder.Services.AddSingleton<EmailQueue>();
builder.Services.AddHostedService<EmailWorker>();

// Authentication
builder.Services.AddAuthentication(ApiKeyConstants.AuthenticationScheme)
    .AddScheme<AuthenticationSchemeOptions, ApiKeyAuthHandler>(ApiKeyConstants.AuthenticationScheme, null);
builder.Services.AddAuthorization();

// CORS
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins(appSettings.AllowedOrigins)
            .AllowAnyMethod()
            .AllowAnyHeader()
            .WithExposedHeaders("X-Request-Id");
    });
});

// Rate limiting - removed for .NET 8 compatibility

// OpenAPI/Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "EmailBlast API",
        Version = "v1",
        Description = "Bulk email delivery API with templating and personalization"
    });

    c.AddSecurityDefinition(ApiKeyConstants.AuthenticationScheme, new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.ApiKey,
        In = ParameterLocation.Header,
        Name = ApiKeyConstants.HeaderName,
        Description = "API Key authentication"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = ApiKeyConstants.AuthenticationScheme
                }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// Ensure database is created and migrated
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

// Middleware
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

// Swagger UI
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Static files for web demo
if (appSettings.EnableWebDemo)
{
    var webDemoPath = Path.Combine(builder.Environment.ContentRootPath, "WebDemo");

    app.UseDefaultFiles(new DefaultFilesOptions
    {
        FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(webDemoPath),
        RequestPath = "/demo"
    });

    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(webDemoPath),
        RequestPath = "/demo"
    });
}

// Map endpoints
app.MapHealthEndpoints();
app.MapTemplatesEndpoints();
app.MapSendEndpoints();
app.MapUploadsEndpoints();

// Root redirect
app.MapGet("/", () => Results.Redirect("/swagger"))
    .ExcludeFromDescription();

app.Run();
