using CIBDataQuality.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CIBDataQuality.Application.DTOs
{
    /// <summary>Columns null or empty = all columns except the excluded ones. SampleRows null = full table.</summary>
    public record CreateProfileRunRequest(
        string ConnectionName,
        string DatabaseName,
        string TableName,
        List<string>? Columns,
        int? SampleRows,
        string? CdeId);

    public record ProfileRunDto(
        long Id,
        string ConnectionName,
        string DatabaseName,
        string TableName,
        int? SampleRows,
        string? CdeId,
        RunStatus Status,
        TriggerType TriggerType,
        int? ScheduleId,
        string RequestedBy,
        DateTime QueuedAt,
        DateTime? StartedAt,
        DateTime? FinishedAt,
        int TotalColumns,
        int CompletedColumns,
        int FailedColumns,
        int? QueuePosition,
        string? ErrorMessage);

    public class ProfileRunQuery
    {
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public string? DatabaseName { get; set; }
        public string? TableName { get; set; }
        public RunStatus? Status { get; set; }
        public TriggerType? TriggerType { get; set; }
        public DateTime? FromUtc { get; set; }
        public DateTime? ToUtc { get; set; }
    }

    public record PagedResult<T>(IReadOnlyList<T> Items, int TotalCount, int Page, int PageSize);

    public record ExportFileDto(string FileName, byte[] Content);

}
