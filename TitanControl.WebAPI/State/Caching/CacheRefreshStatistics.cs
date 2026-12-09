namespace TitanControl.WebAPI.State.Caching;

public sealed record CacheRefreshStatistics(
    long Accepted,
    long RejectedGeneration,
    long RejectedSequence)
{
    public long Rejected =>
        RejectedGeneration + RejectedSequence;

    public long Total =>
        Accepted + Rejected;

    public double AcceptancePercentage =>
        Total == 0
            ? 0
            : Accepted * 100d / Total;
}