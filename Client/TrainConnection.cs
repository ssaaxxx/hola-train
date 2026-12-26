namespace Hola.Train;

internal record TrainAccount(string Binding, string DisplayName, string? Site = null);
internal sealed class TrainConnectionException(string message, bool uncertain = true, bool loginRequired = false) : Exception(message)
{
    internal bool Uncertain { get; } = uncertain;
    internal bool LoginRequired { get; } = loginRequired;
}

internal interface ITrainConnection
{
    Task<TrainResult> SendAsync(string binding, TrainCommand input, CancellationToken ct);
}
