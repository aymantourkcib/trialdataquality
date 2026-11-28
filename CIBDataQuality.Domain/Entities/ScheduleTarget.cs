using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CIBDataQuality.Domain.Entities
{
    /// <summary>One table a schedule profiles.</summary>
    public class ScheduleTarget
    {
        public int Id { get; set; }

        public int ScheduleId { get; set; }
        public Schedule Schedule { get; set; } = null!;

        public int Order { get; set; }

        public string ConnectionName { get; set; } = string.Empty;
        public string DatabaseName { get; set; } = string.Empty;
        public string TableName { get; set; } = string.Empty;

        /// <summary>Comma-separated column names. Null = all columns.</summary>
        public string? Columns { get; set; }

        public int? SampleRows { get; set; }
        public string? CdeId { get; set; }
    }
}
