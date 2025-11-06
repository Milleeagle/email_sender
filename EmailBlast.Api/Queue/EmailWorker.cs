using EmailBlast.Api.Data;
using EmailBlast.Api.Email;
using Microsoft.EntityFrameworkCore;

namespace EmailBlast.Api.Queue;

public class EmailWorker : BackgroundService
{
    private readonly EmailQueue _queue;
    private readonly IServiceProvider _serviceProvider;
    private readonly QueueSettings _queueSettings;
    private readonly ILogger<EmailWorker> _logger;

    public EmailWorker(
        EmailQueue queue,
        IServiceProvider serviceProvider,
        QueueSettings queueSettings,
        ILogger<EmailWorker> logger)
    {
        _queue = queue;
        _serviceProvider = serviceProvider;
        _queueSettings = queueSettings;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("EmailWorker started with concurrency {Concurrency}", _queueSettings.MaxConcurrency);

        var semaphore = new SemaphoreSlim(_queueSettings.MaxConcurrency);
        var tasks = new List<Task>();

        await foreach (var jobId in _queue.DequeueAllAsync(stoppingToken))
        {
            await semaphore.WaitAsync(stoppingToken);

            var task = Task.Run(async () =>
            {
                try
                {
                    await ProcessJobAsync(jobId, stoppingToken);
                }
                finally
                {
                    semaphore.Release();
                }
            }, stoppingToken);

            tasks.Add(task);

            // Clean up completed tasks
            tasks.RemoveAll(t => t.IsCompleted);
        }

        await Task.WhenAll(tasks);
    }

    private async Task ProcessJobAsync(int jobId, CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var composer = scope.ServiceProvider.GetRequiredService<EmailComposer>();
        var smtpProvider = scope.ServiceProvider.GetRequiredService<SmtpEmailProvider>();
        var sendGridProvider = scope.ServiceProvider.GetRequiredService<SendGridEmailProvider>();

        var job = await dbContext.EmailJobs.FindAsync(new object[] { jobId }, cancellationToken);
        if (job == null)
        {
            _logger.LogWarning("Job {JobId} not found", jobId);
            return;
        }

        if (job.Status == "Sent" || job.Status == "Failed")
        {
            _logger.LogInformation("Job {JobId} already in terminal state {Status}", jobId, job.Status);
            return;
        }

        job.Status = "Sending";
        job.StartedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        IEmailProvider provider = job.Provider.ToLowerInvariant() switch
        {
            "sendgrid" => sendGridProvider,
            _ => smtpProvider
        };

        EmailSendResult? result = null;
        Exception? lastException = null;

        for (int attempt = 1; attempt <= _queueSettings.MaxRetries; attempt++)
        {
            job.Attempts = attempt;

            try
            {
                _logger.LogInformation("Processing job {JobId}, attempt {Attempt}/{MaxRetries}", jobId, attempt, _queueSettings.MaxRetries);

                var message = await composer.ComposeAsync(job, cancellationToken);
                result = await provider.SendAsync(message, cancellationToken);

                if (result.Success)
                {
                    job.Status = "Sent";
                    job.ProviderResponseId = result.ProviderResponseId;
                    job.CompletedAt = DateTime.UtcNow;
                    job.LastError = null;

                    await dbContext.SaveChangesAsync(cancellationToken);
                    _logger.LogInformation("Job {JobId} completed successfully", jobId);
                    return;
                }
                else
                {
                    job.LastError = result.ErrorMessage;
                    _logger.LogWarning("Job {JobId} attempt {Attempt} failed: {Error}", jobId, attempt, result.ErrorMessage);
                }
            }
            catch (Exception ex)
            {
                lastException = ex;
                job.LastError = ex.Message;
                _logger.LogError(ex, "Job {JobId} attempt {Attempt} threw exception", jobId, attempt);
            }

            await dbContext.SaveChangesAsync(cancellationToken);

            // Exponential backoff before retry
            if (attempt < _queueSettings.MaxRetries)
            {
                var delaySeconds = _queueSettings.BaseRetryDelaySeconds * Math.Pow(2, attempt - 1);
                await Task.Delay(TimeSpan.FromSeconds(delaySeconds), cancellationToken);
            }
        }

        // All retries exhausted
        job.Status = "Failed";
        job.CompletedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        _logger.LogError("Job {JobId} failed after {MaxRetries} attempts", jobId, _queueSettings.MaxRetries);
    }
}
