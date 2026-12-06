using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TitanControl.WebAPI.Transport;

namespace TitanControl.WebAPI.Diagnostics
{
    public readonly record struct HttpRequestMeasurement(
        TitanEndpoint Endpoint,
        TimeSpan Duration,
        int? StatusCode,
        bool ResponseReceived);
}
