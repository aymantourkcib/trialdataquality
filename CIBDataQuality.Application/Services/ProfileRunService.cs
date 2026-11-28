using CIBDataQuality.Application.Common;
using CIBDataQuality.Application.DTOs;
using CIBDataQuality.Application.Interfaces;
using CIBDataQuality.Application.Mapping;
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
    public class ProfileRunService(
    IAppDbContext db,
    ITeradataConnectionFactory connections,
    ITeradataMetadataReader metadataReader,
    IProfileRunQueue queue,
    IRunCancellationRegistry cancellationRegistry,
    IExcelExporter excelExporter,
    IAuditService audit,
    ICurrentUserService currentUser,
    IOptions<ProfilingOptions> profilingOptions,
    ILogger<ProfileRunService> logger) : IProfileRunService
    {
        private const string EntityType = nameof(ProfileRun);
        private readonly ProfilingOptions _options = profilingOptions.Value;

        public Task<ProfileRunDto> CreateAsync(CreateProfileRunRequest request, CancellationToken cancellationToken) =>
            QueueRunAsync(request, TriggerType.Manual, null, currentUser.UserName, cancellationToken);

        public async Task<ProfileRunDto> QueueRunAsync(
            CreateProfileRunRequest request,
            TriggerType triggerType,
            int? scheduleId,
            string requestedBy,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(request.ConnectionName)
                || string.IsNullOrWhiteSpace(request.DatabaseName)
                || string.IsNullOrWhiteSpace(request.TableName))
                throw new BadRequestException("Connection, database and table are required.");

            if (!connections.Exists(request.ConnectionName))
                throw new NotFoundException($"Teradata connection '{request.ConnectionName}' is not configured.");

            if (request.SampleRows is <= 0)
                throw new BadRequestException("Sample rows must be greater than zero.");

            var databaseName = request.DatabaseName.Trim();
            var tableName = request.TableName.Trim();

            var metadata = await metadataReader.GetColumnsAsync(request.ConnectionName, databaseName, tableName, cancellationToken);
            if (metadata.Count == 0)
                throw new NotFoundException($"Table {databaseName}.{tableName} was not found or has no readable columns.");

            var profilable = metadata.Where(c => !ColumnFilter.IsExcluded(c, _options)).ToList();

            var requested = request.Columns?
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .Select(c => c.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var selected = profilable;
            if (requested is { Count: > 0 })
            {
                var unknown = requested
                    .Where(r => !profilable.Any(c => c.ColumnName.Equals(r, StringComparison.OrdinalIgnoreCase)))
                    .ToList();
                if (unknown.Count > 0)
                    throw new BadRequestException(
                        $"These columns don't exist or are excluded from profiling: {string.Join(", ", unknown)}.");

                selected = profilable
                    .Where(c => requested.Contains(c.ColumnName, StringComparer.OrdinalIgnoreCase))
                    .ToList();
            }

            if (selected.Count == 0)
                throw new BadRequestException($"Table {databaseName}.{tableName} has no columns to profile.");

            var run = new ProfileRun
            {
                ConnectionName = request.ConnectionName,
                DatabaseName = databaseName,
                TableName = tableName,
                SampleRows = request.SampleRows,
                CdeId = string.IsNullOrWhiteSpace(request.CdeId) ? null : request.CdeId.Trim(),
                Status = RunStatus.Queued,
                TriggerType = triggerType,
                ScheduleId = scheduleId,
                RequestedBy = requestedBy,
                QueuedAt = DateTime.UtcNow,
                TotalColumns = selected.Count
            };

            foreach (var column in selected)
            {
                run.Columns.Add(new ProfileColumnResult
                {
                    Ordinal = column.ColumnId,
                    ColumnName = column.ColumnName,
                    DeclaredType = column.DeclaredType,
                    CharacterSet = column.CharacterSet,
                    IsPrimaryIndex = column.IsPrimaryIndex,
                    IsUniqueIndex = column.IsUniqueIndex,
                    Status = ColumnStatus.Pending
                });
            }

            db.ProfileRuns.Add(run);
            await db.SaveChangesAsync(cancellationToken);

            await queue.EnqueueAsync(run.Id, cancellationToken);

            logger.LogInformation(
                "Profile run {RunId} queued by {User} for {Database}.{Table} ({Columns} columns, sample {Sample}, trigger {Trigger})",
                run.Id, requestedBy, databaseName, tableName, selected.Count,
                run.SampleRows?.ToString() ?? "full", triggerType);

            await audit.LogAsync("ProfileRunQueued", EntityType, run.Id.ToString(),
                $"{request.ConnectionName}: {databaseName}.{tableName}; columns={selected.Count}; " +
                $"sample={run.SampleRows?.ToString() ?? "full"}; trigger={triggerType}; scheduleId={scheduleId?.ToString() ?? "-"}",
                userName: requestedBy);

            return await GetAsync(run.Id, cancellationToken);
        }

        public async Task<ProfileRunDto> GetAsync(long id, CancellationToken cancellationToken)
        {
            var run = await db.ProfileRuns.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
                      ?? throw new NotFoundException($"Profile run {id} was not found.");

            int? position = null;
            if (run.Status == RunStatus.Queued)
            {
                position = await db.ProfileRuns.CountAsync(r =>
                    r.Status == RunStatus.Queued
                    && (r.QueuedAt < run.QueuedAt || (r.QueuedAt == run.QueuedAt && r.Id < run.Id)),
                    cancellationToken) + 1;
            }

            return run.ToDto(position);
        }

        public async Task<PagedResult<ProfileRunDto>> ListAsync(ProfileRunQuery query, CancellationToken cancellationToken)
        {
            var page = Math.Max(1, query.Page);
            var pageSize = Math.Clamp(query.PageSize, 1, 200);

            var runs = db.ProfileRuns.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(query.DatabaseName))
                runs = runs.Where(r => r.DatabaseName.Contains(query.DatabaseName));
            if (!string.IsNullOrWhiteSpace(query.TableName))
                runs = runs.Where(r => r.TableName.Contains(query.TableName));
            if (query.Status.HasValue)
                runs = runs.Where(r => r.Status == query.Status.Value);
            if (query.TriggerType.HasValue)
                runs = runs.Where(r => r.TriggerType == query.TriggerType.Value);
            if (query.FromUtc.HasValue)
                runs = runs.Where(r => r.QueuedAt >= query.FromUtc.Value);
            if (query.ToUtc.HasValue)
                runs = runs.Where(r => r.QueuedAt <= query.ToUtc.Value);

            var total = await runs.CountAsync(cancellationToken);
            var items = await runs
                .OrderByDescending(r => r.QueuedAt)
                .ThenByDescending(r => r.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            return new PagedResult<ProfileRunDto>(items.Select(r => r.ToDto(null)).ToList(), total, page, pageSize);
        }

        public async Task<ProfileRunDto> CancelAsync(long id, CancellationToken cancellationToken)
        {
            var run = await db.ProfileRuns.Include(r => r.Columns).FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
                      ?? throw new NotFoundException($"Profile run {id} was not found.");

            switch (run.Status)
            {
                case RunStatus.Queued:
                    run.Status = RunStatus.Cancelled;
                    run.FinishedAt = DateTime.UtcNow;
                    foreach (var column in run.Columns.Where(c => c.Status == ColumnStatus.Pending))
                        column.Status = ColumnStatus.Cancelled;
                    await db.SaveChangesAsync(cancellationToken);

                    logger.LogInformation("Queued profile run {RunId} cancelled by {User}", id, currentUser.UserName);
                    await audit.LogAsync("ProfileRunCancelled", EntityType, id.ToString(), "Cancelled while queued");
                    break;

                case RunStatus.Running:
                    if (!cancellationRegistry.Cancel(id))
                        throw new BadRequestException($"Profile run {id} is not executing on this server right now.");

                    logger.LogInformation("Cancel requested for running profile run {RunId} by {User}", id, currentUser.UserName);
                    await audit.LogAsync("ProfileRunCancelRequested", EntityType, id.ToString(), "Cancel requested while running");
                    break;

                default:
                    throw new BadRequestException($"Profile run {id} is already {run.Status}.");
            }

            return await GetAsync(id, cancellationToken);
        }

        public async Task<IReadOnlyList<ColumnSummaryDto>> GetColumnsAsync(long runId, CancellationToken cancellationToken)
        {
            await EnsureRunExistsAsync(runId, cancellationToken);

            var columns = await db.ProfileColumnResults.AsNoTracking()
                .Where(c => c.ProfileRunId == runId)
                .OrderBy(c => c.Ordinal)
                .ToListAsync(cancellationToken);

            return columns.Select(c => c.ToSummaryDto()).ToList();
        }

        public async Task<ColumnDetailDto> GetColumnDetailAsync(long runId, string columnName, CancellationToken cancellationToken)
        {
            var column = await db.ProfileColumnResults.AsNoTracking()
                             .Include(c => c.InferredTypes)
                             .Include(c => c.TopValues)
                             .FirstOrDefaultAsync(c => c.ProfileRunId == runId && c.ColumnName == columnName, cancellationToken)
                         ?? throw new NotFoundException($"Column {columnName} was not found in profile run {runId}.");

            return column.ToDetailDto();
        }

        public async Task<ExportFileDto> ExportAsync(long id, CancellationToken cancellationToken)
        {
            var run = await GetAsync(id, cancellationToken);
            if (run.Status is not (RunStatus.Completed or RunStatus.CompletedWithErrors))
                throw new BadRequestException($"Only completed runs can be exported. Run {id} is {run.Status}.");

            var columns = await db.ProfileColumnResults.AsNoTracking()
                .Include(c => c.InferredTypes)
                .Include(c => c.TopValues)
                .Where(c => c.ProfileRunId == id)
                .OrderBy(c => c.Ordinal)
                .ToListAsync(cancellationToken);

            var content = excelExporter.ExportRun(run, columns.Select(c => c.ToDetailDto()).ToList());
            var fileName = $"Profile_{run.DatabaseName}_{run.TableName}_{run.Id}_{run.QueuedAt:yyyyMMdd}.xlsx";

            logger.LogInformation("Profile run {RunId} exported to Excel by {User}", id, currentUser.UserName);
            await audit.LogAsync("ProfileRunExported", EntityType, id.ToString(), fileName);

            return new ExportFileDto(fileName, content);
        }

        public async Task<IReadOnlyList<long>> RequeueInterruptedRunsAsync(CancellationToken cancellationToken)
        {
            var interrupted = await db.ProfileRuns
                .Include(r => r.Columns)
                .Where(r => r.Status == RunStatus.Running)
                .ToListAsync(cancellationToken);

            foreach (var run in interrupted)
            {
                run.Status = RunStatus.Queued;
                foreach (var column in run.Columns.Where(c => c.Status == ColumnStatus.Running))
                {
                    column.Status = ColumnStatus.Pending;
                    column.StartedAt = null;
                }
            }

            if (interrupted.Count > 0)
            {
                await db.SaveChangesAsync(cancellationToken);
                foreach (var run in interrupted)
                {
                    logger.LogWarning("Profile run {RunId} was interrupted by a restart and is queued again", run.Id);
                    await audit.LogAsync("ProfileRunRequeuedAfterRestart", EntityType, run.Id.ToString(),
                        "Finished columns kept; remaining columns will be profiled", userName: SystemUsers.System);
                }
            }

            return await db.ProfileRuns.AsNoTracking()
                .Where(r => r.Status == RunStatus.Queued)
                .OrderBy(r => r.QueuedAt)
                .ThenBy(r => r.Id)
                .Select(r => r.Id)
                .ToListAsync(cancellationToken);
        }

        private async Task EnsureRunExistsAsync(long runId, CancellationToken cancellationToken)
        {
            if (!await db.ProfileRuns.AnyAsync(r => r.Id == runId, cancellationToken))
                throw new NotFoundException($"Profile run {runId} was not found.");
        }
    }
}
