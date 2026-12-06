using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace TitanControl.WebAPI.Transport
{
    public sealed class TitanHttpResponseException(
        HttpStatusCode statusCode,
        string? errorTitle,
        string? errorDetail) : HttpRequestException(
            errorTitle ?? $"Titan returned HTTP {(int)statusCode}.",
            null,
            statusCode)
    {
        public string? ErrorTitle { get; } = errorTitle;

        public string? ErrorDetail { get; } = errorDetail;
    }
}
