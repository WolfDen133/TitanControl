using TitanControl.WebAPI.Transport;

namespace TitanControl.WebAPI.State.Polling;

internal readonly record struct HandlePageKey(
    TitanEndpoint Endpoint,
    string Group,
    int Page);