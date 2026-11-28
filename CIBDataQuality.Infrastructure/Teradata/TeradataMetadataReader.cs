using CIBDataQuality.Application.Interfaces;
using CIBDataQuality.Application.Models;
using CIBDataQuality.Application.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CIBDataQuality.Infrastructure.Teradata
{
    /// <summary>Reads DBC dictionary views. No table data is scanned.</summary>
    public class TeradataMetadataReader(
        ITeradataConnectionFactory connections,
        IOptions<TeradataOptions> options,
        ILogger<TeradataMetadataReader> logger) : ITeradataMetadataReader
    {
        private readonly int _timeout = options.Value.CommandTimeoutSeconds;

        // DBC.TablesVX only lists objects the service account can access.
        private const string DatabasesSql = """
        SELECT DISTINCT TRIM(DatabaseName)
        FROM DBC.TablesVX
        WHERE TableKind IN ('T', 'V', 'O')
        ORDER BY 1
        """;

        private const string TablesSql = """
        SELECT TRIM(TableName), TableKind
        FROM DBC.TablesVX
        WHERE DatabaseName = ? AND TableKind IN ('T', 'V', 'O')
        ORDER BY 1
        """;

        private const string ColumnsSql = """
        SELECT ColumnId, TRIM(ColumnName), ColumnType, ColumnLength, CharType, Nullable
        FROM DBC.ColumnsV
        WHERE DatabaseName = ? AND TableName = ?
        ORDER BY ColumnId
        """;

        // IndexType P = primary index, Q = partitioned primary index. UniqueFlag Y = unique.
        private const string IndicesSql = """
        SELECT TRIM(ColumnName), IndexType, UniqueFlag
        FROM DBC.IndicesV
        WHERE DatabaseName = ? AND TableName = ?
        """;

        public async Task<IReadOnlyList<string>> GetDatabasesAsync(string connectionName, CancellationToken cancellationToken)
        {
            await using var connection = await connections.OpenAsync(connectionName, cancellationToken);
            await using var command = CreateCommand(connection, DatabasesSql);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);

            var result = new List<string>();
            while (await reader.ReadAsync(cancellationToken))
                result.Add(reader.GetString(0).Trim());

            logger.LogDebug("Read {Count} databases from {Connection}", result.Count, connectionName);
            return result;
        }

        public async Task<IReadOnlyList<TeradataTableInfo>> GetTablesAsync(string connectionName, string databaseName, CancellationToken cancellationToken)
        {
            await using var connection = await connections.OpenAsync(connectionName, cancellationToken);
            await using var command = CreateCommand(connection, TablesSql, databaseName);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);

            var result = new List<TeradataTableInfo>();
            while (await reader.ReadAsync(cancellationToken))
                result.Add(new TeradataTableInfo(reader.GetString(0).Trim(), reader.GetString(1).Trim()));

            logger.LogDebug("Read {Count} tables of {Database} from {Connection}", result.Count, databaseName, connectionName);
            return result;
        }

        public async Task<IReadOnlyList<TeradataColumnInfo>> GetColumnsAsync(
            string connectionName, string databaseName, string tableName, CancellationToken cancellationToken)
        {
            await using var connection = await connections.OpenAsync(connectionName, cancellationToken);

            // Primary / unique index flags per column (views have none).
            var primaryIndex = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var uniqueIndex = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            await using (var command = CreateCommand(connection, IndicesSql, databaseName, tableName))
            await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
            {
                while (await reader.ReadAsync(cancellationToken))
                {
                    var column = reader.GetString(0).Trim();
                    var indexType = reader.IsDBNull(1) ? "" : reader.GetString(1).Trim();
                    var unique = !reader.IsDBNull(2) && reader.GetString(2).Trim() == "Y";

                    if (indexType is "P" or "Q") primaryIndex.Add(column);
                    if (unique) uniqueIndex.Add(column);
                }
            }

            var result = new List<TeradataColumnInfo>();
            await using (var command = CreateCommand(connection, ColumnsSql, databaseName, tableName))
            await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
            {
                while (await reader.ReadAsync(cancellationToken))
                {
                    var columnId = Convert.ToInt32(reader.GetValue(0));
                    var name = reader.GetString(1).Trim();
                    var typeCode = reader.IsDBNull(2) ? null : reader.GetString(2).Trim();
                    int? lengthBytes = reader.IsDBNull(3) ? null : Convert.ToInt32(reader.GetValue(3));
                    int? charType = reader.IsDBNull(4) ? null : Convert.ToInt32(reader.GetValue(4));
                    bool? nullable = reader.IsDBNull(5) ? null : reader.GetString(5).Trim() == "Y";

                    var characterSet = TeradataTypeNames.CharacterSet(charType);

                    // ColumnLength is in bytes; UNICODE uses 2 bytes per character.
                    var characterLength = characterSet == "UNICODE" && lengthBytes.HasValue ? lengthBytes / 2 : lengthBytes;

                    result.Add(new TeradataColumnInfo(
                        columnId,
                        name,
                        typeCode,
                        TeradataTypeNames.Format(typeCode, characterLength),
                        characterSet,
                        nullable,
                        primaryIndex.Contains(name),
                        uniqueIndex.Contains(name)));
                }
            }

            logger.LogDebug("Read {Count} columns of {Database}.{Table} from {Connection}",
                result.Count, databaseName, tableName, connectionName);
            return result;
        }

        private DbCommand CreateCommand(DbConnection connection, string sql, params object[] parameters)
        {
            var command = connection.CreateCommand();
            command.CommandText = sql;
            command.CommandTimeout = _timeout;

            foreach (var value in parameters)
            {
                var parameter = command.CreateParameter();
                parameter.Value = value;
                command.Parameters.Add(parameter);
            }

            return command;
        }
    }
}
