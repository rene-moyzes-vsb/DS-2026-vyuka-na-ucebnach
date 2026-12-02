namespace sp.DTO
{
    public sealed record MemberDto(
        int MemberId,
        string FirstName,
        string LastName,
        DateTime RegisteredAt,
        bool IsActive);
}
