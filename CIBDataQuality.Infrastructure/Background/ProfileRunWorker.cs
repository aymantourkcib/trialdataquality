using CIBDataQuality.Application.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CIBDataQuality.Infrastructure.Background
{
    /// <summary>Single consumer of the run queue: runs execute strictly one at a time.</summary>
    public class ProfileRunWorker(
        IProfileRunQueue queue,
        IServiceScopeFactory scopeFactory,
        ILogger<ProfileRunWorker> logger) : BackgroundService
    {
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            logger.LogInformation("Profile run worker started");

            await RecoverAsync(stoppingToken);

            try
            {
                await foreach (var runId in queue.ReadAllAsync(stoppingToken))
                {
                    try
                    {
                        using var scope = scopeFactory.CreateScope();
                        var executor = scope.ServiceProvider.GetRequiredService<IProfileExecutor>();
                        await executor.ExecuteAsync(runId, stoppingToken);
                    }
                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                    {
                        break;
                    }
                    catch (Exception ex)
                    {
                        logger.LogError(ex, "Unhandled error while executing profile run {RunId}", runId);
                    }
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // Normal shutdown.
            }

            logger.LogInformation("Profile run worker stopped");
        }

        /// <summary>Puts runs interrupted by a restart, and runs still queued, back in the in-memory queue.</summary>
        private async Task RecoverAsync(CancellationToken stoppingToken)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var runs = scope.ServiceProvider.GetRequiredService<IProfileRunService>();
                var queued = await runs.RequeueInterruptedRunsAsync(stoppingToken);

                foreach (var runId in queued)
                    await queue.EnqueueAsync(runId, stoppingToken);

                if (queued.Count > 0)
                    logger.LogInformation("Re-queued {Count} profile runs at startup", queued.Count);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Could not recover queued profile runs at startup");
            }
        }
    }
}
