using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TitanControl.WebAPI.Queue.Continuous;

namespace TitanControl.WebAPI.Dispatching.Scheduling
{
    public sealed record CommandScheduleOptions
    {
        public TimeSpan? MaxQueueAge { get; init; }

        public OrderingBoundary Boundary { get; init; }
            = OrderingBoundary.Global;

        public ContinuousControlKey? Target { get; init; }
    }
}
