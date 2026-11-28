using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CIBDataQuality.Application.Interfaces
{
    public interface IProfileExecutor
    {
        /// <summary>Profiles every pending column of a queued run, one column at a time.</summary>
        Task ExecuteAsync(long runId, CancellationToken stoppingToken);
    }
}
