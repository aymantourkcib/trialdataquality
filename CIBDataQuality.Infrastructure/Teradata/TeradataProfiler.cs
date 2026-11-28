using CIBDataQuality.Application.Interfaces;
using CIBDataQuality.Application.Models;
using CIBDataQuality.Application.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CIBDataQuality.Infrastructure.Teradata
{
    public class TeradataProfiler(
    IOptions<TeradataOptions> options,
    ILogger<TeradataProfiler> logger) : ITeradataProfiler
    {
        private readonly TeradataOptions _options = options.Value;

        public async Task SetQueryBandAsync(DbConnection connection, long runId, CancellationToken cancellationToken)
        {
            var app = _options.QueryBandApp.Replace("'", "").Replace(";", "").Replace("=", "");
            await using var command = connection.CreateCommand();
            command.CommandText = $"SET QUERY_BAND = 'App={app};RunId={runId};' FOR SESSION;";
            command.CommandTimeout = _options.CommandTimeoutSeconds;
            await command.ExecuteNonQueryAsync(cancellationToken);

            logger.LogDebug("Query band set for run {RunId}", runId);
        }

        public async Task<ColumnProfileRawResult> ProfileColumnAsync(
            DbConnection connection,
            string databaseName,
            string tableName,
            string columnName,
            int? sampleRows,
            CancellationToken cancellationToken)
        {
            var source = TeradataSql.BuildSource(databaseName, tableName, sampleRows);
            var column = TeradataSql.QuoteIdentifier(columnName);

            // Query 1 - inferred data type
            var inferred = new List<InferredTypeRow>();
            await ReadAsync(connection, Render(ProfilingQueryTemplates.InferredDataType), "inferred data type", columnName, reader =>
            {
                inferred.Add(new InferredTypeRow(
                    AsString(reader, 0) ?? "UNKNOWN",
                    AsLong(reader, 1) ?? 0,
                    AsDecimal(reader, 2) ?? 0));
            }, cancellationToken);

            // Query 2 - basic profiling (one row)
            BasicStatsRow? stats = null;
            await ReadAsync(connection, Render(ProfilingQueryTemplates.BasicProfile), "basic profile", columnName, reader =>
            {
                stats ??= new BasicStatsRow(
                    AsLong(reader, 0),
                    AsLong(reader, 1),
                    AsDecimal(reader, 2),
                    AsLong(reader, 3),
                    AsLong(reader, 4),
                    AsString(reader, 5),
                    AsString(reader, 6),
                    AsInt(reader, 7),
                    AsInt(reader, 8));
            }, cancellationToken);

            if (stats is null)
                throw new InvalidOperationException($"The basic profile query returned no row for column {columnName}.");

            // Query 3 - top 10 values
            var topValues = new List<ValueFrequencyRow>();
            await ReadAsync(connection, Render(ProfilingQueryTemplates.TopValues), "top values", columnName, reader =>
            {
                topValues.Add(new ValueFrequencyRow(
                    AsString(reader, 0),
                    AsLong(reader, 1) ?? 0,
                    AsDecimal(reader, 2) ?? 0));
            }, cancellationToken);

            return new ColumnProfileRawResult(inferred, stats, topValues);

            string Render(string template) => ProfilingQueryTemplates.Render(template, source, column);
        }

        private async Task ReadAsync(
            DbConnection connection,
            string sql,
            string queryName,
            string columnName,
            Action<DbDataReader> readRow,
            CancellationToken cancellationToken)
        {
            logger.LogDebug("Running {Query} query for column {Column}: {Sql}", queryName, columnName, sql);
            var started = DateTime.UtcNow;

            await using var command = connection.CreateCommand();
            command.CommandText = sql;
            command.CommandTimeout = _options.CommandTimeoutSeconds;

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            var rows = 0;
            while (await reader.ReadAsync(cancellationToken))
            {
                readRow(reader);
                rows++;
            }

            logger.LogInformation("{Query} query for column {Column} returned {Rows} rows in {Seconds:0.0}s",
                queryName, columnName, rows, (DateTime.UtcNow - started).TotalSeconds);
        }

        private static string? AsString(DbDataReader reader, int ordinal)
        {
            if (reader.IsDBNull(ordinal)) return null;
            var value = reader.GetValue(ordinal);
            return value switch
            {
                string s => s,
                DateTime d => d.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
                IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
                _ => value.ToString()
            };
        }

        private static long? AsLong(DbDataReader reader, int ordinal) =>
            reader.IsDBNull(ordinal) ? null : Convert.ToInt64(reader.GetValue(ordinal), CultureInfo.InvariantCulture);

        private static int? AsInt(DbDataReader reader, int ordinal) =>
            reader.IsDBNull(ordinal) ? null : Convert.ToInt32(reader.GetValue(ordinal), CultureInfo.InvariantCulture);

        private static decimal? AsDecimal(DbDataReader reader, int ordinal) =>
            reader.IsDBNull(ordinal) ? null : Convert.ToDecimal(reader.GetValue(ordinal), CultureInfo.InvariantCulture);
    }
}
