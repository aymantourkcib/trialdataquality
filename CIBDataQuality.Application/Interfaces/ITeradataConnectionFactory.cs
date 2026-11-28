using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CIBDataQuality.Application.Interfaces
{
    public interface ITeradataConnectionFactory
    {
        IReadOnlyList<string> ConnectionNames { get; }

        bool Exists(string connectionName);

        /// <summary>Opens a new connection. The caller disposes it.</summary>
        Task<DbConnection> OpenAsync(string connectionName, CancellationToken cancellationToken);
    }
}
