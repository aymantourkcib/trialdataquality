using CIBDataQuality.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CIBDataQuality.Domain.Entities
{
    /// <summary>One profiling run of one Teradata table or view.</summary>
    public class ProfileRun
    {
        public long Id { get; set; }

        public string ConnectionName { get; set; } = string.Empty;
        public string DatabaseName { get; set; } = string.Empty;
        public string TableName { get; set; } = string.Empty;

        /// <summary>Null = full table. A value = Teradata SAMPLE n rows.</summary>
        public int? SampleRows { get; set; }

        public string? CdeId { get; set; }

        public RunStatus Status { get; set; } = RunStatus.Queued;
        public TriggerType TriggerType { get; set; } = TriggerType.Manual;

        public int? ScheduleId { get; set; }
        public Schedule? Schedule { get; set; }

        public string RequestedBy { get; set; } = string.Empty;

        public DateTime QueuedAt { get; set; }
        public DateTime? StartedAt { get; set; }
        public DateTime? FinishedAt { get; set; }

        public int TotalColumns { get; set; }
        public int CompletedColumns { get; set; }
        public int FailedColumns { get; set; }

        public string? ErrorMessage { get; set; }

        public ICollection<ProfileColumnResult> Columns { get; set; } = new List<ProfileColumnResult>();
    }
}
