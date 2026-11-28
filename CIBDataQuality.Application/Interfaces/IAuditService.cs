using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CIBDataQuality.Application.Interfaces
{
    public interface IAuditService
    {
        /// <summary>
        /// Writes one action to the AuditLog table and to the application log.
        /// Never throws: a failed audit write is logged, not raised.
        /// </summary>
        Task LogAsync(
            string action,
            string? entityType = null,
            string? entityId = null,
            string? details = null,
            bool success = true,
            string? userName = null);
    }
}
