using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CIBDataQuality.Application.Options
{
    public class ProfilingOptions
    {
        public const string SectionName = "Profiling";

        /// <summary>Fixed column names that are never profiled.</summary>
        public List<string> ExcludedColumns { get; set; } = new();

        /// <summary>Label the inferred data type query returns for null/empty values. Ignored by the mixed-type check.</summary>
        public string NullEmptyTypeLabel { get; set; } = "NULL / EMPTY";

        /// <summary>Time zone of schedule run times (Windows id).</summary>
        public string TimeZoneId { get; set; } = "Egypt Standard Time";

        /// <summary>How often the scheduler checks for due schedules.</summary>
        public int SchedulerPollSeconds { get; set; } = 60;
    }
}
