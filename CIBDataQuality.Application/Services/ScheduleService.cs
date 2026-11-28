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
    public class ScheduleService(
    IAppDbContext db,
    IProfileRunService profileRuns,
    ITeradataConnectionFactory connections,
    IAuditService audit,
    ICurrentUserService currentUser,
    IOptions<ProfilingOptions> profilingOptions,
    ILogger<ScheduleService> logger) : IScheduleService
    {
        private const string EntityType = nameof(Schedule);
        private readonly TimeZoneInfo _timeZone = TimeZoneInfo.FindSystemTimeZoneById(profilingOptions.Value.TimeZoneId);

        public async Task<IReadOnlyList<ScheduleDto>> GetAllAsync(CancellationToken cancellationToken)
        {
            var schedules = await db.Schedules.AsNoTracking()
                .Include(s => s.Targets)
                .OrderBy(s => s.Name)
                .ToListAsync(cancellationToken);

            return schedules.Select(s => s.ToDto()).ToList();
        }

        public async Task<ScheduleDto> GetAsync(int id, CancellationToken cancellationToken)
        {
            var schedule = await db.Schedules.AsNoTracking()
                               .Include(s => s.Targets)
                               .FirstOrDefaultAsync(s => s.Id == id, cancellationToken)
                           ?? throw new NotFoundException($"Schedule {id} was not found.");

            return schedule.ToDto();
        }

        public async Task<ScheduleDto> CreateAsync(SaveScheduleRequest request, CancellationToken cancellationToken)
        {
            Validate(request);

            var now = DateTime.UtcNow;
            var schedule = new Schedule
            {
                JobType = JobType.Profile,
                CreatedBy = currentUser.UserName,
                CreatedAt = now
            };
            ApplyRequest(schedule, request, now);

            db.Schedules.Add(schedule);
            await db.SaveChangesAsync(cancellationToken);

            logger.LogInformation("Schedule {ScheduleId} '{Name}' created by {User}", schedule.Id, schedule.Name, currentUser.UserName);
            await audit.LogAsync("ScheduleCreated", EntityType, schedule.Id.ToString(), Describe(schedule));

            return await GetAsync(schedule.Id, cancellationToken);
        }

        public async Task<ScheduleDto> UpdateAsync(int id, SaveScheduleRequest request, CancellationToken cancellationToken)
        {
            Validate(request);

            var schedule = await db.Schedules.Include(s => s.Targets).FirstOrDefaultAsync(s => s.Id == id, cancellationToken)
                           ?? throw new NotFoundException($"Schedule {id} was not found.");

            var before = Describe(schedule);
            var now = DateTime.UtcNow;

            db.ScheduleTargets.RemoveRange(schedule.Targets);
            schedule.Targets.Clear();
            ApplyRequest(schedule, request, now);
            schedule.ModifiedBy = currentUser.UserName;
            schedule.ModifiedAt = now;

            await db.SaveChangesAsync(cancellationToken);

            logger.LogInformation("Schedule {ScheduleId} updated by {User}", id, currentUser.UserName);
            await audit.LogAsync("ScheduleUpdated", EntityType, id.ToString(), $"before: {before} | after: {Describe(schedule)}");

            return await GetAsync(id, cancellationToken);
        }

        public async Task DeleteAsync(int id, CancellationToken cancellationToken)
        {
            var schedule = await db.Schedules.Include(s => s.Targets).FirstOrDefaultAsync(s => s.Id == id, cancellationToken)
                           ?? throw new NotFoundException($"Schedule {id} was not found.");

            var description = Describe(schedule);
            db.Schedules.Remove(schedule);
            await db.SaveChangesAsync(cancellationToken);

            logger.LogInformation("Schedule {ScheduleId} deleted by {User}", id, currentUser.UserName);
            await audit.LogAsync("ScheduleDeleted", EntityType, id.ToString(), description);
        }

        public async Task TriggerDueSchedulesAsync(CancellationToken cancellationToken)
        {
            var now = DateTime.UtcNow;
            var due = await db.Schedules
                .Include(s => s.Targets)
                .Where(s => s.IsActive && s.NextRunAt <= now)
                .ToListAsync(cancellationToken);

            foreach (var schedule in due)
            {
                logger.LogInformation("Schedule {ScheduleId} '{Name}' triggered ({Targets} tables)",
                    schedule.Id, schedule.Name, schedule.Targets.Count);
                await audit.LogAsync("ScheduleTriggered", EntityType, schedule.Id.ToString(),
                    $"{schedule.Name}; tables={schedule.Targets.Count}", userName: SystemUsers.System);

                foreach (var target in schedule.Targets.OrderBy(t => t.Order))
                {
                    var request = new CreateProfileRunRequest(
                        target.ConnectionName,
                        target.DatabaseName,
                        target.TableName,
                        DtoMapper.SplitColumns(target.Columns)?.ToList(),
                        target.SampleRows,
                        target.CdeId);

                    try
                    {
                        await profileRuns.QueueRunAsync(request, TriggerType.Scheduled, schedule.Id, SystemUsers.System, cancellationToken);
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        logger.LogError(ex, "Schedule {ScheduleId}: could not queue {Database}.{Table}",
                            schedule.Id, target.DatabaseName, target.TableName);
                        await audit.LogAsync("ScheduledRunQueueFailed", EntityType, schedule.Id.ToString(),
                            $"{target.DatabaseName}.{target.TableName}: {ex.Message}", success: false, userName: SystemUsers.System);
                    }
                }

                schedule.LastRunAt = now;
                schedule.NextRunAt = NextRun(schedule, now);
                await db.SaveChangesAsync(cancellationToken);

                logger.LogInformation("Schedule {ScheduleId} next run at {NextRunAt:u}", schedule.Id, schedule.NextRunAt);
            }
        }

        private void ApplyRequest(Schedule schedule, SaveScheduleRequest request, DateTime nowUtc)
        {
            schedule.Name = request.Name.Trim();
            schedule.Frequency = request.Frequency;
            schedule.DayOfWeek = request.Frequency == ScheduleFrequency.Weekly ? request.DayOfWeek : null;
            schedule.DayOfMonth = request.Frequency == ScheduleFrequency.Monthly ? request.DayOfMonth : null;
            schedule.RunTime = request.RunTime;
            schedule.IsActive = request.IsActive;
            schedule.NextRunAt = NextRun(schedule, nowUtc);

            var order = 1;
            foreach (var target in request.Targets)
            {
                schedule.Targets.Add(new ScheduleTarget
                {
                    Order = order++,
                    ConnectionName = target.ConnectionName,
                    DatabaseName = target.DatabaseName.Trim(),
                    TableName = target.TableName.Trim(),
                    Columns = DtoMapper.JoinColumns(target.Columns),
                    SampleRows = target.SampleRows,
                    CdeId = string.IsNullOrWhiteSpace(target.CdeId) ? null : target.CdeId.Trim()
                });
            }
        }

        private DateTime NextRun(Schedule schedule, DateTime afterUtc) =>
            ScheduleCalculator.GetNextRunUtc(
                schedule.Frequency, schedule.DayOfWeek, schedule.DayOfMonth, schedule.RunTime, afterUtc, _timeZone);

        private void Validate(SaveScheduleRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Name))
                throw new BadRequestException("Schedule name is required.");
            if (request.Frequency == ScheduleFrequency.Weekly && request.DayOfWeek is null)
                throw new BadRequestException("Weekly schedules need a day of week.");
            if (request.Frequency == ScheduleFrequency.Monthly && request.DayOfMonth is not (>= 1 and <= 31))
                throw new BadRequestException("Monthly schedules need a day of month between 1 and 31.");
            if (request.Targets is not { Count: > 0 })
                throw new BadRequestException("A schedule needs at least one table.");

            foreach (var target in request.Targets)
            {
                if (string.IsNullOrWhiteSpace(target.DatabaseName) || string.IsNullOrWhiteSpace(target.TableName))
                    throw new BadRequestException("Every scheduled table needs a database and a table name.");
                if (!connections.Exists(target.ConnectionName))
                    throw new BadRequestException($"Teradata connection '{target.ConnectionName}' is not configured.");
                if (target.SampleRows is <= 0)
                    throw new BadRequestException("Sample rows must be greater than zero.");
            }
        }

        private static string Describe(Schedule s) =>
            $"{s.Name}; {s.Frequency}; day={(object?)s.DayOfWeek ?? s.DayOfMonth?.ToString() ?? "-"}; time={s.RunTime:HH\\:mm}; " +
            $"active={s.IsActive}; tables=[{string.Join(", ", s.Targets.OrderBy(t => t.Order).Select(t => $"{t.DatabaseName}.{t.TableName}"))}]";
    }
}
