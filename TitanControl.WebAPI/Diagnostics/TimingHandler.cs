using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TitanControl.Logging;
using TitanControl.WebAPI.Transport;

namespace TitanControl.WebAPI.Diagnostics
{
    internal sealed class TimingHandler : DelegatingHandler
    {
        private readonly TitanDiagnostics _diagnostics;
        private readonly TitanEndpoint _endpoint;

        internal TimingHandler(
             TitanDiagnostics diagnostics,
             TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            _diagnostics = diagnostics;
            _endpoint = endpoint;
        }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            long started = Stopwatch.GetTimestamp();

            try
            {
                var response = await base.SendAsync(
                    request,
                    cancellationToken)
                    .ConfigureAwait(false);

                _diagnostics.RecordHttpRequest(
                    new HttpRequestMeasurement(
                        _endpoint,
                        Stopwatch.GetElapsedTime(started),
                        (int)response.StatusCode,
                        ResponseReceived: true));

                return response;
            }
            catch
            {
                _diagnostics.RecordHttpRequest(
                    new HttpRequestMeasurement(
                        _endpoint,
                        Stopwatch.GetElapsedTime(started),
                        StatusCode: null,
                        ResponseReceived: false));

                throw;
            }
        }
    }
}
