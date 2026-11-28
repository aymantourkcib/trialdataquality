using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CIBDataQuality.Infrastructure.Teradata
{
    internal static class TeradataSql
    {
        /// <summary>Quotes a Teradata identifier: MyCol -> "MyCol".</summary>
        public static string QuoteIdentifier(string name) => "\"" + name.Replace("\"", "\"\"") + "\"";

        /// <summary>
        /// The FROM source of every profiling query.
        /// Full table: "DB"."TBL". With sampling: a derived table using Teradata SAMPLE n.
        /// </summary>
        public static string BuildSource(string databaseName, string tableName, int? sampleRows)
        {
            var table = $"{QuoteIdentifier(databaseName)}.{QuoteIdentifier(tableName)}";
            return sampleRows is > 0
                ? $"(SELECT * FROM {table} SAMPLE {sampleRows.Value}) AS src"
                : table;
        }
    }
}
