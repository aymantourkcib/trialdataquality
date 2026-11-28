using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CIBDataQuality.Domain.Entities
{
    /// <summary>One row of the inferred data type query for a column.</summary>
    public class ProfileInferredType
    {
        public long Id { get; set; }

        public long ProfileColumnResultId { get; set; }
        public ProfileColumnResult ColumnResult { get; set; } = null!;

        public string InferredType { get; set; } = string.Empty;
        public long RecordCount { get; set; }
        public decimal Percentage { get; set; }
    }
}
