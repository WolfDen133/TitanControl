using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TitanControl.WebAPI.Transport
{
    public sealed class TitanEndpointUnavailableException : Exception
    {
        public TitanEndpoint Endpoint { get; }

        public TitanEndpointUnavailableException(
            TitanEndpoint endpoint)
            : base(
        $"The Titan '{endpoint}' endpoint " +
        "has not been configured.")
        {
            Endpoint = endpoint;
        }
    }
}
