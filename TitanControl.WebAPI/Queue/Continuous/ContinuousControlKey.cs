using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TitanControl.WebAPI.Transport;

namespace TitanControl.WebAPI.Queue.Continuous
{
    public readonly record struct ContinuousControlKey(
    string Category,
    string Target,
    string Property,
    TitanEndpoint Endpoint = TitanEndpoint.Normal);
}
