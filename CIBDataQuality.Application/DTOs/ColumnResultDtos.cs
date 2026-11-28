using CIBDataQuality.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CIBDataQuality.Application.DTOs
{
    public record ColumnSummaryDto(
    long Id,
    int Ordinal,
    string ColumnName,
    string? DeclaredType,
    string? CharacterSet,
    bool IsPrimaryIndex,
    bool IsUniqueIndex,
    long? RowCount,
    long? NullCount,
    decimal? NullPct,
    long? DistinctCount,
    long? NonDistinctCount,
    string? MinValue,
    string? MaxValue,
    int? MinLength,
    int? MaxLength,
    decimal? UniquenessPct,
    bool? IsFixedLength,
    string? DominantValue,
    decimal? DominantValuePct,
    bool? HasCaseOrSpaceVariants,
    string? CaseOrSpaceVariants,
    bool? HasMixedTypes,
    ColumnStatus Status,
    string? ErrorMessage);

    public record InferredTypeDto(string InferredType, long RecordCount, decimal Percentage);

    public record ValueFrequencyDto(int Rank, string? Value, long Frequency, decimal PctOfTotal);

    public record ColumnDetailDto(
        ColumnSummaryDto Summary,
        IReadOnlyList<InferredTypeDto> InferredTypes,
        IReadOnlyList<ValueFrequencyDto> TopValues);

}
