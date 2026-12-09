using TitanControl.WebAPI.Transport;

namespace TitanControl.WebAPI.Dispatching;

public sealed class TitanCommandFailureException : Exception
{
    public string OperationName { get; }

    public TitanEndpoint Endpoint { get; }

    public CommandFailureDisposition Disposition { get; }

    public TitanCommandFailureException(
        string operationName,
        TitanEndpoint endpoint,
        Exception innerException)
        : base(
            $"Titan command '{operationName}' failed.",
            innerException)
    {
        OperationName = operationName;
        Endpoint = endpoint;

        Disposition =
            CommandFailureClassifier.Classify(
                innerException);
    }

    public bool OutcomeIsUnknown =>
        Disposition ==
        CommandFailureDisposition.OutcomeUnknown;
}