using CIBDataQuality.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CIBDataQuality.Application.DTOs
{
    public record ScheduleTargetRequest(
        string ConnectionName,
        string DatabaseName,
        string TableName,
        List<string>? Columns,
        int? SampleRows,
        string? CdeId);

    /// <summary>DayOfWeek is required for Weekly, DayOfMonth (1-31) for Monthly. RunTime is local time.</summary>
    public record SaveScheduleRequest(
        string Name,
        ScheduleFrequency Frequency,
        DayOfWeek? DayOfWeek,
        int? DayOfMonth,
        TimeOnly RunTime,
        bool IsActive,
        List<ScheduleTargetRequest> Targets);

    public record ScheduleTargetDto(
        int Id,
        int Order,
        string ConnectionName,
        string DatabaseName,
        string TableName,
        IReadOnlyList<string>? Columns,
        int? SampleRows,
        string? CdeId);

    public record ScheduleDto(
        int Id,
        string Name,
        JobType JobType,
        ScheduleFrequency Frequency,
        DayOfWeek? DayOfWeek,
        int? DayOfMonth,
        TimeOnly RunTime,
        bool IsActive,
        DateTime? LastRunAt,
        DateTime NextRunAt,
        string CreatedBy,
        DateTime CreatedAt,
        string? ModifiedBy,
        DateTime? ModifiedAt,
        IReadOnlyList<ScheduleTargetDto> Targets);
}
