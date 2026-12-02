namespace sp.DTO
{
    public sealed record ParticipantDto(
        int ParticipantId,
        int MemberId,
        int TripId,
        bool IsActive,
        bool IsLeader);
}
