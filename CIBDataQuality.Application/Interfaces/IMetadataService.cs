using CIBDataQuality.Application.DTOs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CIBDataQuality.Application.Interfaces
{
    public interface IMetadataService
    {
        IReadOnlyList<string> GetConnections();

        Task<IReadOnlyList<string>> GetDatabasesAsync(string connectionName, CancellationToken cancellationToken);

        Task<IReadOnlyList<TableDto>> GetTablesAsync(string connectionName, string databaseName, CancellationToken cancellationToken);

        Task<IReadOnlyList<ColumnMetadataDto>> GetColumnsAsync(string connectionName, string databaseName, string tableName, CancellationToken cancellationToken);
    }
}
