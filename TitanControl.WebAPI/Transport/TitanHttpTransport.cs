using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http.Json;
using System.Text;
using System.Threading.Tasks;
using TitanControl.WebAPI.Diagnostics;

namespace TitanControl.WebAPI.Transport
{
    public sealed class TitanHttpTransport
    {
        private readonly HttpClient _http;
        private readonly TitanDiagnostics _diagnostics;
        private readonly TitanTransportOptions _options;

        internal TitanHttpTransport(
            HttpClient http,
            TitanTransportOptions options,
            TitanDiagnostics diagnostics)
        {
            ArgumentNullException.ThrowIfNull(http);
            ArgumentNullException.ThrowIfNull(options);
            ArgumentNullException.ThrowIfNull(diagnostics);

            _http = http;
            _options = options;
            _diagnostics = diagnostics;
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

        internal async Task ExecuteCommandAsync(
            string requestPath,
            CancellationToken cancellationToken,
            TimeSpan? timeout = null)
        {
            await ExecuteWithTimeoutAsync(
                async token =>
                {
                    using var response = await _http.GetAsync(
                        requestPath,
                        token).ConfigureAwait(false);

                    response.EnsureSuccessStatusCode();

                    return true;
                },
                requestPath,
                timeout ?? _options.CommandTimeout,
                cancellationToken).ConfigureAwait(false);
        }

        internal Task<TResult?> GetJsonAsync<TResult>(
            string requestPath,
            CancellationToken cancellationToken,
            TimeSpan? timeout = null)
        {
            return ExecuteWithTimeoutAsync(
                async token =>
                {
                    using var response = await _http.GetAsync(
                        requestPath,
                        HttpCompletionOption.ResponseHeadersRead,
                        token).ConfigureAwait(false);

                    response.EnsureSuccessStatusCode();

                    return await response.Content
                        .ReadFromJsonAsync<TResult>(
                            cancellationToken: token)
                        .ConfigureAwait(false);
                },
                requestPath,
                timeout ?? _options.QueryTimeout,
                cancellationToken);
        }
    }
}
