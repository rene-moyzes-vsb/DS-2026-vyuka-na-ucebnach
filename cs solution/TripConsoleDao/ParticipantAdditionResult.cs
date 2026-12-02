namespace TripConsoleDao;

public enum ParticipantAdditionStatus
{
    Created,
    Reactivated,
    MemberNotFound,
    MemberInactive,
    TripNotFound,
    AlreadyActive
}

public sealed record ParticipantAdditionResult(
    ParticipantAdditionStatus Status,
    int? ParticipantId = null);
