using System.Collections.Concurrent;
using System.Net;
namespace TitanControl.Tests.WebAPI.Helpers;
internal sealed class FakeHttpHandler : HttpMessageHandler
{
    public ConcurrentQueue<(HttpMethod Method, Uri Uri)> Requests { get; } = new();
    public Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> Respond { get; set; }
        = (_, _) => Task.FromResult(Json("{}"));
    public static HttpResponseMessage Json(string body, HttpStatusCode status = HttpStatusCode.OK)
        => new(status) { Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json") };
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Enqueue((request.Method, request.RequestUri!));
        return Respond(request, cancellationToken);
    }
}
