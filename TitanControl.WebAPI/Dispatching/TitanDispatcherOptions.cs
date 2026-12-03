using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TitanControl.WebAPI.Dispatching
{
    public class TitanDispatcherOptions
    {
        public bool EnableConcurrentBackgroundQueries 
        { get; init; } = false;

        public int ControlQueueCapacity 
        { get; init; } = 256;

        public int BackgroundQueueCapacity 
        { get; init; } = 32;

        public int ReservedControlSlots 
        { get; init; } = 32;

        public double ContinuousUpdatesPerSecond
        { get; init; } = 30.0;
    }
}
