using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CIBDataQuality.Infrastructure.Teradata
{
    /// <summary>
    /// The three profiling queries, run once per column.
    ///
    /// PASTE YOUR QUERIES HERE. Use these two tokens:
    ///   {{SOURCE}} - in the FROM clause, in place of the table name.
    ///                Becomes "DB"."TABLE", or "(SELECT * FROM "DB"."TABLE" SAMPLE n) AS src" when sampling.
    ///   {{COLUMN}} - every place the column name appears. Becomes "COLUMN_NAME" (quoted).
    ///
    /// The results are read by column POSITION, so keep the output columns in the order listed for each query.
    /// </summary>
    public static class ProfilingQueryTemplates
    {
        /// <summary>
        /// Query 1 - inferred data type. Returns one row per type found.
        /// Output order: 0 INFERRED_DATA_TYPE (text), 1 RECORD_COUNT (integer), 2 PERCENTAGE (decimal).
        /// The null/empty type label must match Profiling:NullEmptyTypeLabel in appsettings.json.
        /// </summary>
        public const string InferredDataType = """
        -- TODO: paste query 1 here
        SELECT CAST(NULL AS VARCHAR(50)) AS INFERRED_DATA_TYPE,
               CAST(0 AS BIGINT)        AS RECORD_COUNT,
               CAST(0 AS DECIMAL(7,2))  AS PERCENTAGE
        FROM {{SOURCE}}
        WHERE 1 = 0 AND {{COLUMN}} IS NOT NULL
        """;

        /// <summary>
        /// Query 2 - basic profiling. Returns exactly one row.
        /// Output order: 0 row_cnt, 1 null_cnt, 2 null_pct, 3 distinct_values, 4 non_distinct_values_cnt,
        ///               5 max_value, 6 min_value, 7 max_length, 8 min_length.
        /// </summary>
        public const string BasicProfile = """
        -- TODO: paste query 2 here
        SELECT CAST(0 AS BIGINT), CAST(0 AS BIGINT), CAST(0 AS DECIMAL(7,2)), CAST(0 AS BIGINT), CAST(0 AS BIGINT),
               CAST(NULL AS VARCHAR(100)), CAST(NULL AS VARCHAR(100)), CAST(NULL AS INTEGER), CAST(NULL AS INTEGER)
        FROM {{SOURCE}}
        WHERE 1 = 0 AND {{COLUMN}} IS NOT NULL
        """;

        /// <summary>
        /// Query 3 - top 10 most frequent values. Keep TOP 10 and WHERE {{COLUMN}} IS NOT NULL.
        /// Output order: 0 value (any type, stored as text), 1 FREQUENCY (integer), 2 PCT_OF_TOTAL (decimal).
        /// </summary>
        public const string TopValues = """
        -- TODO: paste query 3 here
        SELECT TOP 10
               {{COLUMN}},
               COUNT(*) AS FREQUENCY,
               CAST(COUNT(*) * 100.00 / SUM(COUNT(*)) OVER () AS DECIMAL(5,2)) AS PCT_OF_TOTAL
        FROM {{SOURCE}}
        WHERE {{COLUMN}} IS NOT NULL
        GROUP BY {{COLUMN}}
        ORDER BY FREQUENCY DESC
        """;

        public static string Render(string template, string source, string quotedColumn) =>
            template.Replace("{{SOURCE}}", source).Replace("{{COLUMN}}", quotedColumn);
    }
}
