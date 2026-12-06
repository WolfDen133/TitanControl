using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TitanControl.WebAPI.Connection
{
    public enum TitanConnectionStatus
    {
        Unknown,

        Connected,

        NetworkUnreachable,

        ConnectionRefused,

        TimedOut,

        EngineUnavailable,

        HttpError,

        InvalidResponse,

        TransportError
    }
}
