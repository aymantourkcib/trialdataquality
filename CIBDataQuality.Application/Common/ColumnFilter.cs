using CIBDataQuality.Application.Models;
using CIBDataQuality.Application.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CIBDataQuality.Application.Common
{
    public static class ColumnFilter
    {
        /// <summary>Teradata type codes that are never profiled (LOBs, JSON, XML).</summary>
        private static readonly HashSet<string> UnsupportedTypeCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        "BO", "CO", "JN", "XM"
    };

        /// <summary>True when the column is in the fixed exclusion list or has an unsupported type.</summary>
        public static bool IsExcluded(TeradataColumnInfo column, ProfilingOptions options) =>
            options.ExcludedColumns.Contains(column.ColumnName, StringComparer.OrdinalIgnoreCase)
            || (column.ColumnTypeCode is not null && UnsupportedTypeCodes.Contains(column.ColumnTypeCode));
    }
}
