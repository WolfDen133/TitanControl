using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TitanControl.Logging;

namespace TitanControl.WebAPI.Diagnostics
{
    internal sealed class TimingHandler : DelegatingHandler
    {
        private readonly TitanDiagnostics _diagnostics;

        public TimingHandler(TitanDiagnostics diagnostics)
        {
            _diagnostics = diagnostics;
        }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            long startedTimestamp = Stopwatch.GetTimestamp();

            HttpResponseMessage response = await base.SendAsync(
                request,
                cancellationToken).ConfigureAwait(false);

            if (response.IsSuccessStatusCode)
            {
                _diagnostics.RecordHttpLatency(
                    Stopwatch.GetElapsedTime(startedTimestamp));
            }


            return response;
        }
    }
}
