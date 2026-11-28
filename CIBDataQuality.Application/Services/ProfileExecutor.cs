using CIBDataQuality.Application.Common;
using CIBDataQuality.Application.Interfaces;
using CIBDataQuality.Application.Models;
using CIBDataQuality.Application.Options;
using CIBDataQuality.Domain.Entities;
using CIBDataQuality.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CIBDataQuality.Application.Services
{
    public class ProfileExecutor(
    IAppDbContext db,
    ITeradataConnectionFactory connections,
    ITeradataProfiler profiler,
    IRunCancellationRegistry cancellationRegistry,
    IAuditService audit,
    IOptions<ProfilingOptions> profilingOptions,
    ILogger<ProfileExecutor> logger) : IProfileExecutor
    {
        private const string EntityType = nameof(ProfileRun);
        private readonly ProfilingOptions _options = profilingOptions.Value;

        public async Task ExecuteAsync(long runId, CancellationToken stoppingToken)
        {
            var run = await db.ProfileRuns.Include(r => r.Columns).FirstOrDefaultAsync(r => r.Id == runId, stoppingToken);
            if (run is null)
            {
                logger.LogWarning("Profile run {RunId} not found; skipped", runId);
                return;
            }

            if (run.Status != RunStatus.Queued)
            {
                logger.LogInformation("Profile run {RunId} is {Status}; skipped", runId, run.Status);
                return;
            }

            var runToken = cancellationRegistry.Register(runId, stoppingToken);
            try
            {
                run.Status = RunStatus.Running;
                run.StartedAt ??= DateTime.UtcNow;
                await db.SaveChangesAsync(CancellationToken.None);

                logger.LogInformation("Profile run {RunId} started: {Database}.{Table}, {Pending} columns pending",
                    run.Id, run.DatabaseName, run.TableName, run.Columns.Count(c => c.Status == ColumnStatus.Pending));
                await audit.LogAsync("ProfileRunStarted", EntityType, run.Id.ToString(),
                    $"{run.DatabaseName}.{run.TableName}", userName: SystemUsers.System);

                await using var connection = await connections.OpenAsync(run.ConnectionName, runToken);
                await profiler.SetQueryBandAsync(connection, run.Id, runToken);

                // Columns run one after another on one session: no parallel load on Teradata.
                foreach (var column in run.Columns.Where(c => c.Status == ColumnStatus.Pending).OrderBy(c => c.Ordinal).ToList())
                {
                    runToken.ThrowIfCancellationRequested();
                    await ProfileColumnAsync(run, column, connection, runToken);
                }

                run.Status = run.FailedColumns > 0 ? RunStatus.CompletedWithErrors : RunStatus.Completed;
                run.FinishedAt = DateTime.UtcNow;
                await db.SaveChangesAsync(CancellationToken.None);

                logger.LogInformation("Profile run {RunId} finished: {Status}, {Completed} completed, {Failed} failed",
                    run.Id, run.Status, run.CompletedColumns, run.FailedColumns);
                await audit.LogAsync("ProfileRunFinished", EntityType, run.Id.ToString(),
                    $"status={run.Status}; completed={run.CompletedColumns}; failed={run.FailedColumns}",
                    success: run.Status == RunStatus.Completed, userName: SystemUsers.System);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // Application is shutting down: put the run back in the queue; it resumes from the next pending column.
                run.Status = RunStatus.Queued;
                foreach (var column in run.Columns.Where(c => c.Status == ColumnStatus.Running))
                {
                    column.Status = ColumnStatus.Pending;
                    column.StartedAt = null;
                }
                await db.SaveChangesAsync(CancellationToken.None);

                logger.LogWarning("Profile run {RunId} interrupted by application shutdown; it will resume after restart", run.Id);
                await audit.LogAsync("ProfileRunInterrupted", EntityType, run.Id.ToString(),
                    "Application shutdown; run re-queued", success: false, userName: SystemUsers.System);
            }
            catch (OperationCanceledException)
            {
                // Cancelled by a user.
                run.Status = RunStatus.Cancelled;
                run.FinishedAt = DateTime.UtcNow;
                foreach (var column in run.Columns.Where(c => c.Status is ColumnStatus.Pending or ColumnStatus.Running))
                {
                    column.Status = ColumnStatus.Cancelled;
                    column.FinishedAt = DateTime.UtcNow;
                }
                await db.SaveChangesAsync(CancellationToken.None);

                logger.LogInformation("Profile run {RunId} cancelled", run.Id);
                await audit.LogAsync("ProfileRunCancelled", EntityType, run.Id.ToString(),
                    $"Cancelled while running; completed={run.CompletedColumns}", userName: SystemUsers.System);
            }
            catch (Exception ex)
            {
                run.Status = RunStatus.Failed;
                run.FinishedAt = DateTime.UtcNow;
                run.ErrorMessage = ex.Message;
                await db.SaveChangesAsync(CancellationToken.None);

                logger.LogError(ex, "Profile run {RunId} failed", run.Id);
                await audit.LogAsync("ProfileRunFailed", EntityType, run.Id.ToString(), ex.Message,
                    success: false, userName: SystemUsers.System);
            }
            finally
            {
                cancellationRegistry.Remove(runId);
            }
        }

        private async Task ProfileColumnAsync(
            ProfileRun run,
            ProfileColumnResult column,
            System.Data.Common.DbConnection connection,
            CancellationToken runToken)
        {
            column.Status = ColumnStatus.Running;
            column.StartedAt = DateTime.UtcNow;
            column.ErrorMessage = null;
            await db.SaveChangesAsync(CancellationToken.None);

            logger.LogInformation("Run {RunId}: profiling column {Column}", run.Id, column.ColumnName);

            try
            {
                var raw = await profiler.ProfileColumnAsync(
                    connection, run.DatabaseName, run.TableName, column.ColumnName, run.SampleRows, runToken);

                ApplyQueryResults(column, raw);
                ComputedChecks.Apply(column, raw, _options.NullEmptyTypeLabel);

                column.Status = ColumnStatus.Completed;
                column.FinishedAt = DateTime.UtcNow;
                run.CompletedColumns++;
                await db.SaveChangesAsync(CancellationToken.None);

                logger.LogInformation("Run {RunId}: column {Column} completed ({Rows} rows, {Nulls} nulls, {Distinct} distinct)",
                    run.Id, column.ColumnName, column.RowCount, column.NullCount, column.DistinctCount);
                await audit.LogAsync("ColumnProfiled", EntityType, run.Id.ToString(), column.ColumnName,
                    userName: SystemUsers.System);
            }
            catch (OperationCanceledException) when (runToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                column.Status = ColumnStatus.Failed;
                column.ErrorMessage = ex.Message;
                column.FinishedAt = DateTime.UtcNow;
                run.FailedColumns++;
                await db.SaveChangesAsync(CancellationToken.None);

                logger.LogError(ex, "Run {RunId}: column {Column} failed", run.Id, column.ColumnName);
                await audit.LogAsync("ColumnProfileFailed", EntityType, run.Id.ToString(),
                    $"{column.ColumnName}: {ex.Message}", success: false, userName: SystemUsers.System);
            }
        }

        private static void ApplyQueryResults(ProfileColumnResult column, ColumnProfileRawResult raw)
        {
            var stats = raw.BasicStats;
            column.RowCount = stats.RowCount;
            column.NullCount = stats.NullCount;
            column.NullPct = stats.NullPct;
            column.DistinctCount = stats.DistinctCount;
            column.NonDistinctCount = stats.NonDistinctCount;
            column.MaxValue = stats.MaxValue;
            column.MinValue = stats.MinValue;
            column.MaxLength = stats.MaxLength;
            column.MinLength = stats.MinLength;

            foreach (var type in raw.InferredTypes)
            {
                column.InferredTypes.Add(new ProfileInferredType
                {
                    InferredType = type.InferredType.Trim(),
                    RecordCount = type.RecordCount,
                    Percentage = type.Percentage
                });
            }

            var rank = 1;
            foreach (var value in raw.TopValues)
            {
                column.TopValues.Add(new ProfileValueFrequency
                {
                    Rank = rank++,
                    Value = value.Value,
                    Frequency = value.Frequency,
                    PctOfTotal = value.PctOfTotal
                });
            }
        }
    }
}
