using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TitanControl.WebAPI.Diagnostics
{
    public readonly record struct LatencySnapshot(
        int SampleCount,
        double AverageMs,
        double MinimumMs,
        double MaximumMs,
        double P50Ms,
        double P95Ms,
        double P99Ms);
}
