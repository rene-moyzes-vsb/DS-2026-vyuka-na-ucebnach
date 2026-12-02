namespace sp.DTO
{
    public sealed record TripDto(
        int TripId,
        string Name,
        DateOnly StartsOn,
        DateOnly EndsOn,
        decimal? ExpectedCost);
}
