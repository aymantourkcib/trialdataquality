using CIBDataQuality.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CIBDataQuality.Domain.Entities
{
    /// <summary>Profiling result of one column in one run.</summary>
    public class ProfileColumnResult
    {
        public long Id { get; set; }

        public long ProfileRunId { get; set; }
        public ProfileRun Run { get; set; } = null!;

        /// <summary>Teradata ColumnId, used for display order.</summary>
        public int Ordinal { get; set; }
        public string ColumnName { get; set; } = string.Empty;

        // ---- From DBC metadata (no data scan) ----
        public string? DeclaredType { get; set; }
        public string? CharacterSet { get; set; }
        public bool IsPrimaryIndex { get; set; }
        public bool IsUniqueIndex { get; set; }

        // ---- Basic profiling query ----
        public long? RowCount { get; set; }
        public long? NullCount { get; set; }
        public decimal? NullPct { get; set; }
        public long? DistinctCount { get; set; }
        public long? NonDistinctCount { get; set; }
        public string? MaxValue { get; set; }
        public string? MinValue { get; set; }
        public int? MaxLength { get; set; }
        public int? MinLength { get; set; }

        // ---- Computed in .NET from the query results (no extra scan) ----
        /// <summary>Distinct values / non-null rows * 100.</summary>
        public decimal? UniquenessPct { get; set; }
        /// <summary>True when min length = max length.</summary>
        public bool? IsFixedLength { get; set; }
        public string? DominantValue { get; set; }
        public decimal? DominantValuePct { get; set; }
        /// <summary>True when top values contain the same value in different case or with extra spaces.</summary>
        public bool? HasCaseOrSpaceVariants { get; set; }
        /// <summary>The variant groups, e.g. "Cairo | CAIRO".</summary>
        public string? CaseOrSpaceVariants { get; set; }
        /// <summary>True when more than one inferred data type was found (NULL / EMPTY ignored).</summary>
        public bool? HasMixedTypes { get; set; }

        public ColumnStatus Status { get; set; } = ColumnStatus.Pending;
        public string? ErrorMessage { get; set; }
        public DateTime? StartedAt { get; set; }
        public DateTime? FinishedAt { get; set; }

        public ICollection<ProfileInferredType> InferredTypes { get; set; } = new List<ProfileInferredType>();
        public ICollection<ProfileValueFrequency> TopValues { get; set; } = new List<ProfileValueFrequency>();
    }
}
