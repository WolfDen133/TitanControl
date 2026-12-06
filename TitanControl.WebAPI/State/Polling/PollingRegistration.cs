using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TitanControl.WebAPI.State.Polling
{
    internal sealed class PollingRegistration
    {
        internal PollingKey Key { get; }

        internal TimeSpan Interval { get; }

        internal int ReferenceCount { get; set; } = 1;

        internal int ConsecutiveFailures { get; set; }

        internal long? LastCompletedTimestamp { get; set; }

        internal TimeSpan NextInterval { get; set; }

        internal long LastDispatchSequence { get; set; }

        internal Func<CancellationToken, Task> Refresh { get; }

        internal PollingRegistration(
            PollingKey key,
            TimeSpan interval,
            Func<CancellationToken, Task> refresh)
        {
            Key = key;
            Interval = interval;
            Refresh = refresh;

            NextInterval = TimeSpan.Zero;
        }
    }
}
