using TitanControl.WebAPI.Diagnostics;
using TitanControl.WebAPI.Dispatching;
using TitanControl.WebAPI.Transport;
namespace TitanControl.Tests.WebAPI.Helpers;
internal sealed class ApiHarness : IAsyncDisposable
{
    public FakeHttpHandler Handler {get;} = new();
    private readonly HttpClient _http;
    public TitanHttpTransport Transport {get;}
    public TitanCommandDispatcher Dispatcher {get;}
    public ApiHarness()
    {
        _http=new HttpClient(Handler){BaseAddress=new Uri("http://titan.invalid/"),Timeout=Timeout.InfiniteTimeSpan};
        var diagnostics=new TitanDiagnostics();Transport=new TitanHttpTransport(_http,new(),diagnostics);Dispatcher=new TitanCommandDispatcher(diagnostics,new(){ContinuousUpdatesPerSecond=0});Dispatcher.Start();
    }
    public async ValueTask DisposeAsync(){try{await Dispatcher.DisposeAsync();}finally{_http.Dispose();}}
}
