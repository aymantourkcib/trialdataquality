using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CIBDataQuality.Domain.Entities
{
    /// <summary>One of the top 10 most frequent values of a column.</summary>
    public class ProfileValueFrequency
    {
        public long Id { get; set; }

        public long ProfileColumnResultId { get; set; }
        public ProfileColumnResult ColumnResult { get; set; } = null!;

        public int Rank { get; set; }
        public string? Value { get; set; }
        public long Frequency { get; set; }
        public decimal PctOfTotal { get; set; }
    }
}
