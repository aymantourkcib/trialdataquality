using CIBDataQuality.Application.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CIBDataQuality.Application.Interfaces
{
    /// <summary>Reads DBC dictionary views only; never scans table data.</summary>
    public interface ITeradataMetadataReader
    {
        Task<IReadOnlyList<string>> GetDatabasesAsync(string connectionName, CancellationToken cancellationToken);

        Task<IReadOnlyList<TeradataTableInfo>> GetTablesAsync(string connectionName, string databaseName, CancellationToken cancellationToken);

        /// <summary>Columns in ColumnId order, with character set and primary/unique index flags.</summary>
        Task<IReadOnlyList<TeradataColumnInfo>> GetColumnsAsync(string connectionName, string databaseName, string tableName, CancellationToken cancellationToken);
    }
}
