using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using TitanControl.WebAPI.Diagnostics;

namespace TitanControl.WebAPI.Transport
{
    public sealed class TitanHttpTransport
    {
        private readonly HttpClient _normalHttp;

        private readonly HttpClient? _interactiveHttp;
        private readonly TitanDiagnostics _diagnostics;
        private readonly TitanTransportOptions _options;

        internal bool InteractiveConfigured =>  _interactiveHttp is not null;


        internal TitanHttpTransport(
             HttpClient http,
             TitanTransportOptions options,
             TitanDiagnostics diagnostics,
             HttpClient? interactiveHttp = null)
        {
            _normalHttp = http;
            _interactiveHttp = interactiveHttp;

            _options = options;
            _diagnostics = diagnostics;
        }

        internal async Task ExecuteCommandAsync(
            string requestPath,
            CancellationToken cancellationToken,
            TimeSpan? timeout = null,
            TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            HttpClient client = ResolveClient(endpoint);

            await ExecuteWithTimeoutAsync(
                async token =>
                {
                    using var response = await client
                        .GetAsync(requestPath, token)
                        .ConfigureAwait(false);

                    await EnsureSuccessAsync(response, token)
                        .ConfigureAwait(false);

                    return true;
                },
                requestPath,
                timeout ?? _options.CommandTimeout,
                cancellationToken)
                .ConfigureAwait(false);
        }

        internal async Task<TResult?> GetJsonAsync<TResult>(
            string requestPath,
            CancellationToken cancellationToken,
            TimeSpan? timeout = null,
            TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            HttpClient client = ResolveClient(endpoint);

            return await ExecuteWithTimeoutAsync(
                async token =>
                {
                    using var response = await client.GetAsync(
                        requestPath,
                        HttpCompletionOption.ResponseHeadersRead,
                        token)
                        .ConfigureAwait(false);

                    await EnsureSuccessAsync(response, token)
                        .ConfigureAwait(false);

                    return await response.Content
                        .ReadFromJsonAsync<TResult>(
                            cancellationToken: token)
                        .ConfigureAwait(false);
                },
                requestPath,
                timeout ?? _options.QueryTimeout,
                cancellationToken)
                .ConfigureAwait(false);
        }

        internal async Task PostJsonCommandAsync<TPayload>(
            string requestPath,
            TPayload payload,
            CancellationToken cancellationToken,
            TimeSpan? timeout = null,
            TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            HttpClient client = ResolveClient(endpoint);

            await ExecuteWithTimeoutAsync(
                async token =>
                {
                    using var response = await client.PostAsJsonAsync(
                        requestPath, payload, token).ConfigureAwait(false);

                    await EnsureSuccessAsync(response, token)
                    .ConfigureAwait(false);

                    return true;
                },
                requestPath,
                timeout ?? _options.CommandTimeout,
                cancellationToken).ConfigureAwait(false);
        }

        private async Task<TResult> ExecuteWithTimeoutAsync<TResult>(
            Func<CancellationToken, Task<TResult>> operation,
            string requestPath,
            TimeSpan timeout,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            using var timeoutCts =
                new CancellationTokenSource(timeout);

            using var linkedCts =
                CancellationTokenSource.CreateLinkedTokenSource(
                    cancellationToken,
                    timeoutCts.Token);

            try
            {
                return await operation(linkedCts.Token)
                    .ConfigureAwait(false);
            }
            catch (OperationCanceledException exception)
                when (timeoutCts.IsCancellationRequested &&
                     !cancellationToken.IsCancellationRequested)
            {
                _diagnostics?.RecordHttpTimeout();

                throw new TitanRequestTimeoutException(
                    requestPath,
                    timeout,
                    exception);
            }
            catch (HttpRequestException)
            {
                _diagnostics.RecordHttpFailure();
                throw;
            }
        }


        private HttpClient ResolveClient(TitanEndpoint endpoint)
        {
            return endpoint switch
            {
                TitanEndpoint.Normal =>
                    _normalHttp,

                TitanEndpoint.Interactive =>
                    _interactiveHttp ??
                    throw new TitanEndpointUnavailableException(
                        endpoint),

                _ => throw new ArgumentOutOfRangeException(
                    nameof(endpoint))
            };
        }

        private static async Task EnsureSuccessAsync(
            HttpResponseMessage response,
            CancellationToken cancellationToken)
        {
            if (response.IsSuccessStatusCode)
                return;

            string? title = null;
            string? detail = null;

            try
            {
                using var stream = await response.Content
                    .ReadAsStreamAsync(cancellationToken)
                    .ConfigureAwait(false);

                var buffer = new byte[8192];

                int length = 0;

                while (length < buffer.Length)
                {
                    int read = await stream.ReadAsync(
                        buffer.AsMemory(length),
                        cancellationToken)
                        .ConfigureAwait(false);

                    if (read == 0)
                        break;

                    length += read;
                }

                using var document = JsonDocument.Parse(
                    buffer.AsMemory(0, length));

                var root = document.RootElement;

                if (root.ValueKind == JsonValueKind.Object)
                {
                    if (root.TryGetProperty("title", out var t) &&
                        t.ValueKind == JsonValueKind.String)
                    {
                        title = t.GetString();
                    }

                    if (root.TryGetProperty("detail", out var d) &&
                        d.ValueKind == JsonValueKind.String)
                    {
                        detail = d.GetString();
                    }
                }
            }
            catch (JsonException)
            {
                // Titan did not return a recognised JSON error.
                // The original HTTP status is still available.
            }
            catch (IOException)
            {
                // The error response body could not be read.
            }

            throw new TitanHttpResponseException(
                response.StatusCode,
                title,
                detail);
        }
    }
}
