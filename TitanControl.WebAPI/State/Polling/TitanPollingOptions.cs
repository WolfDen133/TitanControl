using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TitanControl.WebAPI.State.Polling
{
    public sealed class TitanPollingOptions
    {
        public bool Enabled { get; init; } = false;

        public TimeSpan PlaybackInterval { get; init; } =
            TimeSpan.FromMilliseconds(500);

        public TimeSpan HandleInterval { get; init; } =
            TimeSpan.FromSeconds(2);

        public TimeSpan SchedulerInterval { get; init; } =
            TimeSpan.FromMilliseconds(50);

        public TimeSpan MinimumRequestSpacing { get; init; } =
            TimeSpan.FromMilliseconds(50);

        public TimeSpan MaximumFailureBackoff { get; init; } =
            TimeSpan.FromSeconds(30);

        public TimeSpan LivePlaybackInterval { get; init; }
            = TimeSpan.FromMilliseconds(150);

        public TimeSpan LiveLocationDiscoveryInterval { get; init; }
            = TimeSpan.FromSeconds(5);

        public TimeSpan ConnectionCheckInterval { get; init; }
            = TimeSpan.FromSeconds(2);

        public int ControlQueuePressureThreshold { get; init; } = 4;

        public int MaximumSubscriptions { get; init; } = 256;
        public int MaximumLiveSubscriptions { get; init; } = 128;
    }
}
