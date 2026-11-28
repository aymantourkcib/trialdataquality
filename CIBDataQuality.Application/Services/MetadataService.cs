using CIBDataQuality.Application.Common;
using CIBDataQuality.Application.DTOs;
using CIBDataQuality.Application.Interfaces;
using CIBDataQuality.Application.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CIBDataQuality.Application.Services
{
    public class MetadataService(
    ITeradataConnectionFactory connections,
    ITeradataMetadataReader reader,
    IOptions<ProfilingOptions> profilingOptions,
    ICurrentUserService currentUser,
    ILogger<MetadataService> logger) : IMetadataService
    {
        private readonly ProfilingOptions _options = profilingOptions.Value;

        public IReadOnlyList<string> GetConnections()
        {
            logger.LogInformation("{User} listed Teradata connections", currentUser.UserName);
            return connections.ConnectionNames;
        }

        public async Task<IReadOnlyList<string>> GetDatabasesAsync(string connectionName, CancellationToken cancellationToken)
        {
            EnsureConnection(connectionName);
            logger.LogInformation("{User} listed databases on {Connection}", currentUser.UserName, connectionName);
            return await reader.GetDatabasesAsync(connectionName, cancellationToken);
        }

        public async Task<IReadOnlyList<TableDto>> GetTablesAsync(string connectionName, string databaseName, CancellationToken cancellationToken)
        {
            EnsureConnection(connectionName);
            logger.LogInformation("{User} listed tables of {Database} on {Connection}", currentUser.UserName, databaseName, connectionName);
            var tables = await reader.GetTablesAsync(connectionName, databaseName, cancellationToken);
            return tables.Select(t => new TableDto(t.TableName, t.TableKind)).ToList();
        }

        public async Task<IReadOnlyList<ColumnMetadataDto>> GetColumnsAsync(string connectionName, string databaseName, string tableName, CancellationToken cancellationToken)
        {
            EnsureConnection(connectionName);
            logger.LogInformation("{User} listed columns of {Database}.{Table} on {Connection}",
                currentUser.UserName, databaseName, tableName, connectionName);

            var columns = await reader.GetColumnsAsync(connectionName, databaseName, tableName, cancellationToken);
            if (columns.Count == 0)
                throw new NotFoundException($"Table {databaseName}.{tableName} was not found or has no readable columns.");

            return columns
                .Select(c => new ColumnMetadataDto(
                    c.ColumnId, c.ColumnName, c.DeclaredType, c.CharacterSet, c.Nullable,
                    c.IsPrimaryIndex, c.IsUniqueIndex, ColumnFilter.IsExcluded(c, _options)))
                .ToList();
        }

        private void EnsureConnection(string connectionName)
        {
            if (!connections.Exists(connectionName))
                throw new NotFoundException($"Teradata connection '{connectionName}' is not configured.");
        }
    }
}
