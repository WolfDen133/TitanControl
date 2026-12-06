using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TitanControl.WebAPI.State.Polling
{
    internal sealed class PollingSubscription : IDisposable
    {
        private Action? _unsubscribe;

        internal PollingSubscription(Action unsubscribe)
        {
            _unsubscribe = unsubscribe;
        }

        public void Dispose()
        {
            Interlocked.Exchange(
                ref _unsubscribe,
                null)?.Invoke();
        }
    }
}
