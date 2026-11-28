using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CIBDataQuality.Application.Models
{
    public record TeradataTableInfo(string TableName, string TableKind);

    /// <summary>Column metadata from DBC.ColumnsV and DBC.IndicesV.</summary>
    public record TeradataColumnInfo(
        int ColumnId,
        string ColumnName,
        string? ColumnTypeCode,
        string? DeclaredType,
        string? CharacterSet,
        bool? Nullable,
        bool IsPrimaryIndex,
        bool IsUniqueIndex);

    /// <summary>Output row of query 1 (inferred data type).</summary>
    public record InferredTypeRow(string InferredType, long RecordCount, decimal Percentage);

    /// <summary>Output row of query 2 (basic profiling).</summary>
    public record BasicStatsRow(
        long? RowCount,
        long? NullCount,
        decimal? NullPct,
        long? DistinctCount,
        long? NonDistinctCount,
        string? MaxValue,
        string? MinValue,
        int? MaxLength,
        int? MinLength);

    /// <summary>Output row of query 3 (value frequency).</summary>
    public record ValueFrequencyRow(string? Value, long Frequency, decimal PctOfTotal);

    public record ColumnProfileRawResult(
        IReadOnlyList<InferredTypeRow> InferredTypes,
        BasicStatsRow BasicStats,
        IReadOnlyList<ValueFrequencyRow> TopValues);

    public static class TeradataTypeNames
    {
        private static readonly Dictionary<string, string> Names = new(StringComparer.OrdinalIgnoreCase)
        {
            ["CV"] = "VARCHAR",
            ["CF"] = "CHAR",
            ["CO"] = "CLOB",
            ["I1"] = "BYTEINT",
            ["I2"] = "SMALLINT",
            ["I"] = "INTEGER",
            ["I8"] = "BIGINT",
            ["D"] = "DECIMAL",
            ["F"] = "FLOAT",
            ["N"] = "NUMBER",
            ["DA"] = "DATE",
            ["AT"] = "TIME",
            ["TS"] = "TIMESTAMP",
            ["TZ"] = "TIME WITH TIME ZONE",
            ["SZ"] = "TIMESTAMP WITH TIME ZONE",
            ["BF"] = "BYTE",
            ["BV"] = "VARBYTE",
            ["BO"] = "BLOB",
            ["JN"] = "JSON",
            ["XM"] = "XML"
        };

        /// <summary>Turns a DBC ColumnType code and character length into e.g. "VARCHAR(50)".</summary>
        public static string? Format(string? code, int? characterLength)
        {
            if (string.IsNullOrWhiteSpace(code)) return null;
            var c = code.Trim();
            var name = Names.TryGetValue(c, out var n) ? n : c;
            return c is "CV" or "CF" or "BV" or "BF" && characterLength.HasValue
                ? $"{name}({characterLength})"
                : name;
        }

        /// <summary>Maps DBC CharType to a character set name.</summary>
        public static string? CharacterSet(int? charType) => charType switch
        {
            1 => "LATIN",
            2 => "UNICODE",
            3 => "KANJISJIS",
            4 => "GRAPHIC",
            5 => "KANJI1",
            _ => null
        };
    }
}
