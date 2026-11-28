using CIBDataQuality.Application.Common;
using CIBDataQuality.Application.Interfaces;
using CIBDataQuality.Application.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Teradata.Client.Provider;

namespace CIBDataQuality.Infrastructure.Teradata
{
    public class TeradataConnectionFactory(
    IOptions<TeradataOptions> options,
    ILogger<TeradataConnectionFactory> logger) : ITeradataConnectionFactory
    {
        private readonly Dictionary<string, string> _connections =
            new(options.Value.Connections, StringComparer.OrdinalIgnoreCase);

        public IReadOnlyList<string> ConnectionNames => _connections.Keys.OrderBy(k => k).ToList();

        public bool Exists(string connectionName) =>
            !string.IsNullOrWhiteSpace(connectionName) && _connections.ContainsKey(connectionName);

        public async Task<DbConnection> OpenAsync(string connectionName, CancellationToken cancellationToken)
        {
            if (!_connections.TryGetValue(connectionName, out var connectionString))
                throw new NotFoundException($"Teradata connection '{connectionName}' is not configured.");

            var connection = new TdConnection(connectionString);
            try
            {
                await connection.OpenAsync(cancellationToken);
                logger.LogDebug("Opened Teradata connection {Connection}", connectionName);
                return connection;
            }
            catch
            {
                await connection.DisposeAsync();
                throw;
            }
        }
    }
}