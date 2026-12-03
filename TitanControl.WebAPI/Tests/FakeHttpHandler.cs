using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace TitanControl.WebAPI.Tests
{
    internal class FakeHttpHandler : HttpMessageHandler
    {
        public TimeSpan ResponseDelay { get; set; }
            = TimeSpan.FromMilliseconds(20);

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            await Task.Delay(
                ResponseDelay,
                cancellationToken);

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{}")
            };
        }
    }
}
