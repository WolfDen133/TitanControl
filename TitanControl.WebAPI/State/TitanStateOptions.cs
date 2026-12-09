using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TitanControl.WebAPI.State.Polling;

namespace TitanControl.WebAPI.State
{
    public sealed class TitanStateOptions
    {
        public int PlaybackCacheCapacity
        {
            get;
            init;
        } = 1024;

        public int HandleCacheCapacity
        {
            get;
            init;
        } = 4096;

        public TimeSpan PlaybackMaximumAge
        {
            get;
            init;
        } = TimeSpan.FromMilliseconds(500);

        public TimeSpan HandleMaximumAge
        {
            get;
            init;
        } = TimeSpan.FromSeconds(5);

        public RuntimeInvalidationMode RuntimeInvalidationMode
        {
            get;
            init;
        } = RuntimeInvalidationMode.Conservative;

        public TitanPollingOptions Polling { get; init; } = new();
        public int LivePlaybackCacheCapacity { get; init; } = 4096;

        public TimeSpan LivePlaybackMaximumAge { get; init; }
            = TimeSpan.FromSeconds(1);
    }
}
