using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CIBDataQuality.Application.Interfaces
{
    /// <summary>In-memory queue of run ids. Read by a single worker, so runs never execute in parallel.</summary>
    public interface IProfileRunQueue
    {
        ValueTask EnqueueAsync(long runId, CancellationToken cancellationToken = default);

        IAsyncEnumerable<long> ReadAllAsync(CancellationToken cancellationToken);
    }
}
