using CIBDataQuality.Application.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Channels;
using System.Threading.Tasks;

namespace CIBDataQuality.Infrastructure.Queue
{
    public class ProfileRunQueue : IProfileRunQueue
    {
        private readonly Channel<long> _channel = Channel.CreateUnbounded<long>(new UnboundedChannelOptions
        {
            SingleReader = true,
            SingleWriter = false
        });

        public ValueTask EnqueueAsync(long runId, CancellationToken cancellationToken = default) =>
            _channel.Writer.WriteAsync(runId, cancellationToken);

        public IAsyncEnumerable<long> ReadAllAsync(CancellationToken cancellationToken) =>
            _channel.Reader.ReadAllAsync(cancellationToken);
    }
}
