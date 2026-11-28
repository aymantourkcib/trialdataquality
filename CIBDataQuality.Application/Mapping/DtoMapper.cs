using CIBDataQuality.Application.DTOs;
using CIBDataQuality.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CIBDataQuality.Application.Mapping
{
    public static class DtoMapper
    {
        public static ProfileRunDto ToDto(this ProfileRun r, int? queuePosition) => new(
            r.Id, r.ConnectionName, r.DatabaseName, r.TableName, r.SampleRows, r.CdeId,
            r.Status, r.TriggerType, r.ScheduleId, r.RequestedBy,
            r.QueuedAt, r.StartedAt, r.FinishedAt,
            r.TotalColumns, r.CompletedColumns, r.FailedColumns,
            queuePosition, r.ErrorMessage);

        public static ColumnSummaryDto ToSummaryDto(this ProfileColumnResult c) => new(
            c.Id, c.Ordinal, c.ColumnName, c.DeclaredType, c.CharacterSet, c.IsPrimaryIndex, c.IsUniqueIndex,
            c.RowCount, c.NullCount, c.NullPct, c.DistinctCount, c.NonDistinctCount,
            c.MinValue, c.MaxValue, c.MinLength, c.MaxLength,
            c.UniquenessPct, c.IsFixedLength, c.DominantValue, c.DominantValuePct,
            c.HasCaseOrSpaceVariants, c.CaseOrSpaceVariants, c.HasMixedTypes,
            c.Status, c.ErrorMessage);

        public static ColumnDetailDto ToDetailDto(this ProfileColumnResult c) => new(
            c.ToSummaryDto(),
            c.InferredTypes
                .OrderByDescending(t => t.RecordCount)
                .Select(t => new InferredTypeDto(t.InferredType, t.RecordCount, t.Percentage))
                .ToList(),
            c.TopValues
                .OrderBy(v => v.Rank)
                .Select(v => new ValueFrequencyDto(v.Rank, v.Value, v.Frequency, v.PctOfTotal))
                .ToList());

        public static ScheduleDto ToDto(this Schedule s) => new(
            s.Id, s.Name, s.JobType, s.Frequency, s.DayOfWeek, s.DayOfMonth, s.RunTime, s.IsActive,
            s.LastRunAt, s.NextRunAt, s.CreatedBy, s.CreatedAt, s.ModifiedBy, s.ModifiedAt,
            s.Targets
                .OrderBy(t => t.Order)
                .Select(t => new ScheduleTargetDto(
                    t.Id, t.Order, t.ConnectionName, t.DatabaseName, t.TableName,
                    SplitColumns(t.Columns), t.SampleRows, t.CdeId))
                .ToList());

        public static IReadOnlyList<string>? SplitColumns(string? columns) =>
            string.IsNullOrWhiteSpace(columns)
                ? null
                : columns.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        public static string? JoinColumns(IEnumerable<string>? columns)
        {
            var list = columns?.Where(c => !string.IsNullOrWhiteSpace(c)).Select(c => c.Trim()).ToList();
            return list is { Count: > 0 } ? string.Join(",", list) : null;
        }
    }
}
