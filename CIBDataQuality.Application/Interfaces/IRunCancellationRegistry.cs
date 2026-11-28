using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CIBDataQuality.Application.Interfaces
{
    /// <summary>Holds a cancellation token per running run so a user can cancel it.</summary>
    public interface IRunCancellationRegistry
    {
        CancellationToken Register(long runId, CancellationToken parentToken);

        /// <summary>False when the run isn't executing right now.</summary>
        bool Cancel(long runId);

        void Remove(long runId);
    }
}
