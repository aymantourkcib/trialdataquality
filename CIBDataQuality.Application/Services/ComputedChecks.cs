using CIBDataQuality.Application.Models;
using CIBDataQuality.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CIBDataQuality.Application.Services
{
    /// <summary>Checks computed in .NET from the three query results. No extra Teradata query.</summary>
    public static class ComputedChecks
    {
        public static void Apply(ProfileColumnResult column, ColumnProfileRawResult raw, string nullEmptyTypeLabel)
        {
            // Uniqueness ratio: distinct values / non-null rows
            var filled = (column.RowCount ?? 0) - (column.NullCount ?? 0);
            column.UniquenessPct = filled > 0 && column.DistinctCount.HasValue
                ? Math.Round(100m * column.DistinctCount.Value / filled, 2)
                : null;

            // Fixed length: min length = max length
            column.IsFixedLength = column.MinLength.HasValue && column.MaxLength.HasValue
                ? column.MinLength == column.MaxLength
                : null;

            // Dominant value: most frequent value and its share
            var top = raw.TopValues.OrderByDescending(v => v.Frequency).FirstOrDefault();
            column.DominantValue = top?.Value;
            column.DominantValuePct = top?.PctOfTotal;

            // Case / space variants among the top values, e.g. "Cairo" vs "CAIRO"
            var variantGroups = raw.TopValues
                .Where(v => v.Value is not null)
                .GroupBy(v => v.Value!.Trim().ToUpperInvariant())
                .Select(g => g.Select(v => v.Value!).Distinct(StringComparer.Ordinal).ToList())
                .Where(values => values.Count > 1)
                .Select(values => string.Join(" | ", values))
                .ToList();
            column.HasCaseOrSpaceVariants = variantGroups.Count > 0;
            column.CaseOrSpaceVariants = variantGroups.Count > 0 ? string.Join("; ", variantGroups) : null;

            // Mixed types: more than one inferred type, ignoring NULL / EMPTY
            column.HasMixedTypes = raw.InferredTypes
                .Where(t => t.RecordCount > 0
                            && !t.InferredType.Trim().Equals(nullEmptyTypeLabel, StringComparison.OrdinalIgnoreCase))
                .Select(t => t.InferredType.Trim().ToUpperInvariant())
                .Distinct()
                .Count() > 1;
        }
    }
}
