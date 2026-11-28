using CIBDataQuality.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CIBDataQuality.Domain.Entities
{
    /// <summary>Runs its targets daily, weekly or monthly.</summary>
    public class Schedule
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;

        public JobType JobType { get; set; } = JobType.Profile;
        public ScheduleFrequency Frequency { get; set; }

        /// <summary>Weekly schedules only.</summary>
        public DayOfWeek? DayOfWeek { get; set; }

        /// <summary>Monthly schedules only (1-31). Runs on the month's last day when the day doesn't exist.</summary>
        public int? DayOfMonth { get; set; }

        /// <summary>Local time (configured time zone).</summary>
        public TimeOnly RunTime { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime? LastRunAt { get; set; }
        public DateTime NextRunAt { get; set; }

        public string CreatedBy { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public string? ModifiedBy { get; set; }
        public DateTime? ModifiedAt { get; set; }

        public ICollection<ScheduleTarget> Targets { get; set; } = new List<ScheduleTarget>();
    }
}
