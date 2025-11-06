# EmailBlast API

A lightweight, production-ready .NET 8 minimal API for bulk email delivery with templating, personalization, and queue-based processing.

## Features

- **Bulk Email Delivery**: Send thousands of personalized emails efficiently
- **Templating**: Scriban-based templating with variable substitution and conditionals
- **Multiple Providers**: SMTP and SendGrid support with easy provider abstraction
- **Queue System**: Channel-based background processing with retry and exponential backoff
- **Personalization**: Dynamic token replacement with complex objects
- **Attachments & Inline Images**: Full support for file attachments and embedded images
- **CSV Upload**: Bulk send from CSV files with automatic mapping
- **Rate Limiting**: Configurable per-IP and global rate limits
- **API Key Authentication**: Simple, secure authentication
- **OpenAPI/Swagger**: Full API documentation
- **CORS Enabled**: Web-friendly with configurable origins
- **Docker Ready**: Multi-stage Dockerfile for production deployment
- **SQLite Storage**: Lightweight persistence for jobs, templates, and logs

## Quick Start

### Prerequisites

- .NET 8 SDK
- (Optional) Docker

### Run Locally

```bash
# Restore packages
cd EmailBlast.Api
dotnet restore

# Apply migrations and create database
dotnet ef database update

# Run the application
dotnet run

# Access Swagger UI
open http://localhost:5000/swagger

# Access demo web interface
open http://localhost:5000/demo
```

### Run with Docker

```bash
# Build image
cd EmailBlast.Api
docker build -t emailblast-api .

# Run container
docker run -p 8080:8080 \
  -e EMAILBLAST__API_KEY=your-secret-key \
  -e EMAILBLAST__SMTP__HOST=smtp.gmail.com \
  -e EMAILBLAST__SMTP__PORT=587 \
  -e EMAILBLAST__SMTP__USER=your-email@gmail.com \
  -e EMAILBLAST__SMTP__PASSWORD=your-password \
  -e EMAILBLAST__EMAIL__FROMADDRESS=noreply@example.com \
  emailblast-api

# Access the API
open http://localhost:8080/swagger
```

## Configuration

Configuration is loaded from `appsettings.json` and can be overridden with environment variables using the `EMAILBLAST__` prefix.

### Environment Variables

```bash
# API Authentication
EMAILBLAST__API_KEY=your-secret-key

# Email Settings
EMAILBLAST__EMAIL__DEFAULTPROVIDER=smtp          # or "sendgrid"
EMAILBLAST__EMAIL__FROMADDRESS=noreply@example.com
EMAILBLAST__EMAIL__FROMNAME=EmailBlast

# SMTP Configuration
EMAILBLAST__SMTP__HOST=smtp.gmail.com
EMAILBLAST__SMTP__PORT=587
EMAILBLAST__SMTP__USER=your-email@gmail.com
EMAILBLAST__SMTP__PASSWORD=your-app-password
EMAILBLAST__SMTP__ENABLESSL=true

# SendGrid Configuration
EMAILBLAST__SENDGRID__APIKEY=SG.xxxxxxxxxxxxx

# Queue Settings
EMAILBLAST__QUEUE__MAXCONCURRENCY=10
EMAILBLAST__QUEUE__MAXRETRIES=3
EMAILBLAST__QUEUE__BASERETRYDELAYSECONDS=5

# Rate Limiting
EMAILBLAST__RATELIMITING__PERMITLIMIT=60
EMAILBLAST__RATELIMITING__WINDOWSECONDS=60

# CORS
EMAILBLAST__ALLOWEDORIGINS__0=http://localhost:3000
EMAILBLAST__ALLOWEDORIGINS__1=http://localhost:8080

# Database
EMAILBLAST__DATABASE=Data Source=emails.db

# Web Demo
EMAILBLAST__ENABLEWEBDEMO=true
```

## API Usage

### Authentication

All API requests require the `X-API-Key` header:

```bash
curl -H "X-API-Key: your-secret-key" http://localhost:5000/api/templates
```

### 1. Create a Template

```bash
curl -X POST http://localhost:5000/api/templates \
  -H "Content-Type: application/json" \
  -H "X-API-Key: dev-key-12345" \
  -d '{
    "name": "welcome-email",
    "subject": "Welcome {{name}}!",
    "htmlBody": "<h1>Hello {{name}}!</h1><p>Welcome to {{company}}.</p>"
  }'
```

### 2. Send a Single Email

```bash
curl -X POST http://localhost:5000/api/send \
  -H "Content-Type: application/json" \
  -H "X-API-Key: dev-key-12345" \
  -d '{
    "to": "user@example.com",
    "templateName": "welcome-email",
    "data": {
      "name": "Alice",
      "company": "Acme Corp"
    },
    "provider": "smtp"
  }'
```

Response:
```json
{
  "jobId": 1,
  "status": "Queued"
}
```

### 3. Send Batch Emails (JSON)

```bash
curl -X POST http://localhost:5000/api/send/batch \
  -H "Content-Type: application/json" \
  -H "X-API-Key: dev-key-12345" \
  -d '{
    "templateName": "welcome-email",
    "provider": "smtp",
    "items": [
      {
        "to": "alice@example.com",
        "data": { "name": "Alice", "company": "Acme" }
      },
      {
        "to": "bob@example.com",
        "data": { "name": "Bob", "company": "TechCo" }
      }
    ]
  }'
```

### 4. Send Batch Emails (CSV)

Create a CSV file (`recipients.csv`):
```csv
to,name,company
alice@example.com,Alice,Acme Corp
bob@example.com,Bob,Tech Corp
charlie@example.com,Charlie,Dev Ltd
```

Send:
```bash
curl -X POST http://localhost:5000/api/send/batch \
  -H "X-API-Key: dev-key-12345" \
  -F "file=@recipients.csv" \
  -F "templateName=welcome-email" \
  -F "provider=smtp"
```

### 5. Check Job Status

```bash
curl -H "X-API-Key: dev-key-12345" \
  http://localhost:5000/api/send/jobs/1
```

Response:
```json
{
  "id": 1,
  "to": "user@example.com",
  "status": "Sent",
  "attempts": 1,
  "lastError": null,
  "providerResponseId": "250 2.0.0 OK",
  "createdAt": "2025-01-15T10:30:00Z",
  "startedAt": "2025-01-15T10:30:01Z",
  "completedAt": "2025-01-15T10:30:02Z"
}
```

### 6. Upload Inline Images

```bash
curl -X POST http://localhost:5000/api/uploads/inline \
  -H "X-API-Key: dev-key-12345" \
  -F "files=@logo.png"
```

Response:
```json
{
  "images": [
    {
      "contentId": "abc123",
      "fileName": "logo.png",
      "contentType": "image/png",
      "size": 12345,
      "usage": "<img src=\"cid:abc123\" alt=\"logo.png\" />",
      "base64": "iVBORw0KGgo..."
    }
  ]
}
```

## Templating

EmailBlast uses [Scriban](https://github.com/scriban/scriban) for templating, supporting:

### Variables
```html
<h1>Hello {{name}}!</h1>
<p>Your email is {{email}}</p>
```

### Objects
```html
<p>{{user.name}} from {{user.company}}</p>
```

### Conditionals
```html
{{ if is_premium }}
  <p>Thank you for being a premium member!</p>
{{ else }}
  <p>Upgrade to premium today!</p>
{{ end }}
```

### Loops
```html
<ul>
{{ for item in items }}
  <li>{{item.name}}: ${{item.price}}</li>
{{ end }}
</ul>
```

### Partials

Create reusable partial templates:

```bash
# Create header partial
curl -X POST http://localhost:5000/api/templates \
  -H "Content-Type: application/json" \
  -H "X-API-Key: dev-key-12345" \
  -d '{
    "name": "header",
    "type": "Partial",
    "htmlBody": "<header><img src=\"logo.png\"><h1>{{company}}</h1></header>"
  }'

# Use in template
{
  "htmlBody": "{{ header }}<p>Email content here</p>"
}
```

## Provider Setup

### SMTP (Gmail Example)

1. Enable 2-factor authentication in Gmail
2. Create an App Password: https://myaccount.google.com/apppasswords
3. Configure:
   ```bash
   EMAILBLAST__SMTP__HOST=smtp.gmail.com
   EMAILBLAST__SMTP__PORT=587
   EMAILBLAST__SMTP__USER=your-email@gmail.com
   EMAILBLAST__SMTP__PASSWORD=your-app-password
   EMAILBLAST__SMTP__ENABLESSL=true
   ```

### SendGrid

1. Sign up at https://sendgrid.com
2. Create an API key
3. Configure:
   ```bash
   EMAILBLAST__SENDGRID__APIKEY=SG.xxxxxxxxxxxxx
   EMAILBLAST__EMAIL__DEFAULTPROVIDER=sendgrid
   ```

## Development

### Create Migration

```bash
cd EmailBlast.Api
dotnet ef migrations add InitialCreate
dotnet ef database update
```

### Add NuGet Package

```bash
cd EmailBlast.Api
dotnet add package PackageName
```

## Project Structure

```
EmailBlast.Api/
├── Program.cs                    # Application entry point
├── AppSettings.cs                # Configuration models
├── appsettings.json              # Configuration file
├── Dockerfile                    # Docker build instructions
├── Auth/
│   └── ApiKeyAuthHandler.cs      # API key authentication
├── Email/
│   ├── IEmailProvider.cs         # Provider abstraction
│   ├── SmtpEmailProvider.cs      # SMTP implementation
│   ├── SendGridEmailProvider.cs  # SendGrid implementation
│   ├── EmailComposer.cs          # Message composition
│   ├── EmailJob.cs               # Job entity
│   ├── EmailTemplate.cs          # Template entity
│   ├── AttachmentRecord.cs       # Attachment entity
│   └── Rendering/
│       └── TemplateRenderer.cs   # Scriban templating
├── Queue/
│   ├── EmailQueue.cs             # Channel-based queue
│   └── EmailWorker.cs            # Background worker
├── Data/
│   ├── AppDbContext.cs           # EF Core context
│   └── Migrations/               # Database migrations
├── Endpoints/
│   ├── TemplatesEndpoints.cs     # Template CRUD
│   ├── SendEndpoints.cs          # Send operations
│   ├── UploadsEndpoints.cs       # File uploads
│   └── HealthEndpoints.cs        # Health checks
├── Security/
│   └── ApiKeyConstants.cs        # Auth constants
└── WebDemo/
    ├── index.html                # Demo web UI
    └── sdk.js                    # JavaScript SDK
```

## Web Demo

Access the interactive demo at `/demo` when `EnableWebDemo` is true:

1. Create email templates
2. Send test emails with personalization
3. Upload CSV files for bulk sending
4. View real-time job status

## JavaScript SDK

Use the included SDK in your web applications:

```html
<script src="/demo/sdk.js"></script>
<script>
  const client = new EmailBlastClient('http://localhost:5000', 'your-api-key');

  // Create template
  await client.createTemplate({
    name: 'welcome',
    subject: 'Welcome {{name}}!',
    htmlBody: '<h1>Hello {{name}}</h1>'
  });

  // Send email
  const result = await client.send({
    to: 'user@example.com',
    templateName: 'welcome',
    data: { name: 'Alice' }
  });

  // Check status
  const status = await client.getJob(result.jobId);
</script>
```

## Security & Compliance

### Security Features
- API key authentication
- Rate limiting per IP
- Input sanitization (HTML script tag removal)
- Configurable payload size limits
- CORS with origin whitelist

### Compliance Notes
⚠️ **Important**: This API does not include built-in compliance features for:
- CAN-SPAM Act (unsubscribe links, physical address)
- GDPR (consent tracking, data retention)
- Email preference management

You must implement these features separately based on your jurisdiction and use case.

### Recommendations
- Add unsubscribe links to all marketing templates
- Implement preference center for recipients
- Log consent and maintain audit trails
- Provide data deletion endpoints
- Include physical mailing address in footers

## Idempotency

Prevent duplicate sends by providing an idempotency key:

```bash
curl -X POST http://localhost:5000/api/send \
  -H "Content-Type: application/json" \
  -H "X-API-Key: dev-key-12345" \
  -d '{
    "to": "user@example.com",
    "subject": "Test",
    "html": "<p>Test</p>",
    "idempotencyKey": "unique-key-123"
  }'
```

Subsequent requests with the same key will return the original job without creating duplicates.

## Monitoring

### Health Endpoints

```bash
# Basic health check
curl http://localhost:5000/health

# Ready check (includes database connectivity)
curl http://localhost:5000/health/ready
```

### Logging

The application uses structured logging to console. Configure log levels in `appsettings.json`:

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "EmailBlast.Queue.EmailWorker": "Debug"
    }
  }
}
```

## Troubleshooting

### Emails not sending

1. Check job status: `GET /api/send/jobs/{id}`
2. Review logs for errors
3. Verify provider credentials
4. Test provider settings with a simple email client

### Database locked errors

SQLite has limited concurrency. For high-throughput scenarios, consider:
- Using PostgreSQL or SQL Server
- Reducing `MaxConcurrency` in queue settings
- Enabling WAL mode: `Data Source=emails.db;Mode=ReadWriteCreate;Cache=Shared`

### Rate limiting issues

Adjust rate limits in configuration:
```bash
EMAILBLAST__RATELIMITING__PERMITLIMIT=120
EMAILBLAST__RATELIMITING__WINDOWSECONDS=60
```

## Testing

No unit tests are included by design (as requested). To manually test:

1. Start the API: `dotnet run`
2. Open Swagger UI: `http://localhost:5000/swagger`
3. Use demo web interface: `http://localhost:5000/demo`
4. Run curl commands from examples above

## License

MIT License - see [LICENSE](LICENSE) file for details.

## Contributing

1. Fork the repository
2. Create a feature branch
3. Commit your changes
4. Push to the branch
5. Create a Pull Request

## Support

For issues and questions:
- Open an issue on GitHub
- Check existing issues for solutions
- Review the Swagger documentation at `/swagger`

---

**Built with ❤️ using .NET 8 Minimal API**
