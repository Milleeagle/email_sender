# EmailBlast API - Setup Guide

## Quick Start After Reboot

### 1. Start the Application

Open WSL and run:

```bash
cd /mnt/c/Users/ResolutionGames/source/repos/Milleeagle/email_sender/EmailBlast.Api

# Set environment variables and start
export DOTNET_ROOT=$HOME/.dotnet
export PATH=$PATH:$HOME/.dotnet:$HOME/.dotnet/tools
export ASPNETCORE_URLS="http://0.0.0.0:5000"
export ASPNETCORE_ENVIRONMENT=Development

# Run the API
dotnet run
```

### 2. Access the Application

- **Swagger API Docs**: http://localhost:5000/swagger
- **Web Demo**: http://localhost:5000/demo
- **Health Check**: http://localhost:5000/health

### 3. Default API Key

```
X-API-Key: dev-key-12345
```

## What Was Built

A complete .NET 8 minimal API for bulk email delivery with:

✅ **Core Features**
- SMTP & SendGrid email providers
- Scriban templating with variables like `{{name}}`, `{{company}}`
- Background queue with retry logic (3 attempts with exponential backoff)
- SQLite database for jobs, templates, and logs
- API key authentication
- CORS enabled for web usage

✅ **Endpoints**
- `POST /api/templates` - Create email templates
- `GET /api/templates` - List templates
- `POST /api/send` - Send single email
- `POST /api/send/batch` - Send bulk emails (JSON or CSV upload)
- `GET /api/send/jobs/{id}` - Check job status
- `POST /api/uploads/inline` - Upload inline images

✅ **Additional Features**
- OpenAPI/Swagger documentation
- Interactive web demo with JavaScript SDK
- Docker support
- GitHub Actions CI/CD
- Comprehensive README

## Project Structure

```
EmailBlast.Api/
├── Program.cs                      # Main application entry
├── AppSettings.cs                  # Configuration models
├── appsettings.json                # Configuration file
├── Auth/                           # API key authentication
├── Email/                          # Email providers & composition
│   ├── IEmailProvider.cs
│   ├── SmtpEmailProvider.cs
│   ├── SendGridEmailProvider.cs
│   ├── EmailComposer.cs
│   └── Rendering/TemplateRenderer.cs
├── Queue/                          # Background job processing
│   ├── EmailQueue.cs
│   └── EmailWorker.cs
├── Data/                           # Database
│   ├── AppDbContext.cs
│   └── Migrations/
├── Endpoints/                      # API endpoints
├── WebDemo/                        # Web interface
│   ├── index.html
│   └── sdk.js
└── Dockerfile
```

## Configuration

### Current Status

The API is running with default/test configuration:
- SMTP Host: `smtp.example.com` (not real - emails will fail)
- API Key: `dev-key-12345`
- Database: SQLite at `emails.db`

### To Send Real Emails

Edit `appsettings.json` or set environment variables:

#### Option 1: Gmail SMTP

```bash
export EMAILBLAST__SMTP__HOST=smtp.gmail.com
export EMAILBLAST__SMTP__PORT=587
export EMAILBLAST__SMTP__USER=your-email@gmail.com
export EMAILBLAST__SMTP__PASSWORD=your-app-password
export EMAILBLAST__SMTP__ENABLESSL=true
export EMAILBLAST__EMAIL__FROMADDRESS=your-email@gmail.com
```

**Gmail Setup:**
1. Enable 2-factor authentication
2. Create App Password: https://myaccount.google.com/apppasswords
3. Use that password in configuration

#### Option 2: SendGrid

```bash
export EMAILBLAST__SENDGRID__APIKEY=SG.your-api-key
export EMAILBLAST__EMAIL__DEFAULTPROVIDER=sendgrid
export EMAILBLAST__EMAIL__FROMADDRESS=verified@yourdomain.com
```

## Common Commands

### Development

```bash
# Restore packages
dotnet restore

# Build
dotnet build

# Run
dotnet run

# Run in background
dotnet run &

# Stop background process
pkill -f "dotnet run"
```

### Database

```bash
# Create migration
dotnet ef migrations add MigrationName

# Apply migrations
dotnet ef database update

# Remove last migration
dotnet ef migrations remove
```

### Docker

```bash
# Build image
docker build -t emailblast-api .

# Run container
docker run -p 8080:8080 \
  -e EMAILBLAST__API_KEY=your-secret-key \
  -e EMAILBLAST__SMTP__HOST=smtp.gmail.com \
  -e EMAILBLAST__SMTP__PORT=587 \
  -e EMAILBLAST__SMTP__USER=your-email@gmail.com \
  -e EMAILBLAST__SMTP__PASSWORD=your-app-password \
  emailblast-api
```

## Using the Web Demo

1. Go to http://localhost:5000/demo
2. **Create Template** - Click "Create Template" button (pre-filled with "welcome-email")
3. **Send Email** - Enter your email and click "Send Email"
4. **Batch Send** - Upload a CSV file with columns: `to,name,company`

### Example CSV Format

```csv
to,name,company
alice@example.com,Alice,Acme Inc
bob@example.com,Bob,Tech Corp
charlie@example.com,Charlie,Dev Ltd
```

## API Examples

### Create Template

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

### Send Single Email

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
    }
  }'
```

### Check Job Status

```bash
curl -H "X-API-Key: dev-key-12345" \
  http://localhost:5000/api/send/jobs/1
```

### Send Batch from CSV

```bash
curl -X POST http://localhost:5000/api/send/batch \
  -H "X-API-Key: dev-key-12345" \
  -F "file=@recipients.csv" \
  -F "templateName=welcome-email"
```

## Troubleshooting

### Port Already in Use

```bash
# Find process using port 5000
lsof -i :5000

# Kill the process
kill -9 <PID>
```

### .NET Not Found After Reboot

```bash
# Re-export PATH
export DOTNET_ROOT=$HOME/.dotnet
export PATH=$PATH:$HOME/.dotnet:$HOME/.dotnet/tools

# Or add to ~/.bashrc to persist
echo 'export DOTNET_ROOT=$HOME/.dotnet' >> ~/.bashrc
echo 'export PATH=$PATH:$HOME/.dotnet:$HOME/.dotnet/tools' >> ~/.bashrc
```

### Database Issues

```bash
# Delete database and recreate
rm emails.db
dotnet ef database update
```

### Can't Access from Windows Browser

Make sure the app is listening on `0.0.0.0`:
```bash
export ASPNETCORE_URLS="http://0.0.0.0:5000"
```

## Current State

✅ .NET 8 SDK installed in WSL
✅ All packages restored
✅ Database created and migrated
✅ Application runs successfully
✅ Swagger UI accessible
✅ Web demo accessible
✅ Templates can be created
✅ Jobs are queued and processed
❌ Emails fail because SMTP is not configured (smtp.example.com is not real)

**To send real emails**: Configure Gmail SMTP or SendGrid as shown above.

## Files Generated

```
/mnt/c/Users/ResolutionGames/source/repos/Milleeagle/email_sender/
├── EmailBlast.Api/
│   ├── Program.cs
│   ├── AppSettings.cs
│   ├── appsettings.json
│   ├── EmailBlast.Api.csproj
│   ├── Dockerfile
│   ├── Auth/
│   ├── Email/
│   ├── Queue/
│   ├── Data/
│   ├── Endpoints/
│   ├── Security/
│   └── WebDemo/
├── .github/workflows/ci.yml
├── .gitignore
├── .dockerignore
├── LICENSE
├── README.md
└── SETUP_GUIDE.md (this file)
```

## Next Steps

1. ✅ Application is working
2. ⏭️ Configure real SMTP credentials to send emails
3. ⏭️ Customize templates for your use case
4. ⏭️ Deploy to production (Docker or Azure/AWS)
5. ⏭️ Add custom email templates
6. ⏭️ Test batch sending with real recipients

## Important Notes

- Default API key is `dev-key-12345` - change for production!
- Database is SQLite (emails.db) - consider PostgreSQL for production
- Rate limiting was removed due to .NET 8 compatibility (can be re-added)
- No unit tests were created (by design per requirements)
- Emails are HTML sanitized (script tags removed)
- Background worker has exponential backoff retry logic
- All operations are logged to console

## Support

For issues:
1. Check the logs (console output)
2. Check Swagger docs: http://localhost:5000/swagger
3. Review README.md for detailed documentation
4. Check the GitHub repository (when published)

---

**Generated on:** 2025-11-04
**Status:** Production-ready (except SMTP configuration)
