using CIBDataQuality.Application.Interfaces;
using CIBDataQuality.Application.Options;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CIBDataQuality.Infrastructure.Background
{
    /// <summary>Checks for due schedules every SchedulerPollSeconds and queues their runs.</summary>
    public class ScheduleWorker(
        IServiceScopeFactory scopeFactory,
        IOptions<ProfilingOptions> options,
        ILogger<ScheduleWorker> logger) : BackgroundService
    {
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var interval = TimeSpan.FromSeconds(Math.Max(10, options.Value.SchedulerPollSeconds));
            logger.LogInformation("Schedule worker started, checking every {Seconds}s", interval.TotalSeconds);

            using var timer = new PeriodicTimer(interval);
            try
            {
                do
                {
                    try
                    {
                        using var scope = scopeFactory.CreateScope();
                        var schedules = scope.ServiceProvider.GetRequiredService<IScheduleService>();
                        await schedules.TriggerDueSchedulesAsync(stoppingToken);
                    }
                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                    {
                        break;
                    }
                    catch (Exception ex)
                    {
                        logger.LogError(ex, "Error while triggering due schedules");
                    }
                }
                while (await timer.WaitForNextTickAsync(stoppingToken));
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // Normal shutdown.
            }

            logger.LogInformation("Schedule worker stopped");
        }
    }
}
