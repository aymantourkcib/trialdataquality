using CIBDataQuality.Application.Models;
using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CIBDataQuality.Application.Interfaces
{
    public interface ITeradataProfiler
    {
        /// <summary>Tags the session so DBAs can see which run a query belongs to.</summary>
        Task SetQueryBandAsync(DbConnection connection, long runId, CancellationToken cancellationToken);

        /// <summary>Runs the three profiling queries for one column, one after another.</summary>
        Task<ColumnProfileRawResult> ProfileColumnAsync(
            DbConnection connection,
            string databaseName,
            string tableName,
            string columnName,
            int? sampleRows,
            CancellationToken cancellationToken);
    }

}
