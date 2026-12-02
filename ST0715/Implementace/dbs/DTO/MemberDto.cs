namespace dbs.DTO;

// Ukázkový přenosový objekt pro tabulku public.dbs_items.
public sealed record MemberDto(
    
    int MemberId,
    string FirstName,
    string LastName,
    DateOnly RegisteredAt,
    bool IsActive
    );
