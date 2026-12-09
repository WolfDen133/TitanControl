using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using TitanControl.WebAPI.Transport;

namespace TitanControl.WebAPI.State.Polling;

internal enum PollingKind
{
    Playback,
    Handles,
    LivePlaybackPage,
    HandleDiscovery,
    Connection
}

internal readonly record struct PollingKey(
    PollingKind Kind,
    TitanEndpoint Endpoint,
    int TitanId = 0,
    string HandleGroupId = "",
    int PageIndex = -1,
    bool Verbose = false);
