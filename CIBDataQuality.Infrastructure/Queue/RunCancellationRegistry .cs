using CIBDataQuality.Application.Interfaces;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CIBDataQuality.Infrastructure.Queue
{
    public class RunCancellationRegistry : IRunCancellationRegistry
    {
        private readonly ConcurrentDictionary<long, CancellationTokenSource> _sources = new();

        public CancellationToken Register(long runId, CancellationToken parentToken)
        {
            var source = CancellationTokenSource.CreateLinkedTokenSource(parentToken);
            _sources[runId] = source;
            return source.Token;
        }

        public bool Cancel(long runId)
        {
            if (!_sources.TryGetValue(runId, out var source)) return false;
            source.Cancel();
            return true;
        }

        public void Remove(long runId)
        {
            if (_sources.TryRemove(runId, out var source)) source.Dispose();
        }
    }
}
