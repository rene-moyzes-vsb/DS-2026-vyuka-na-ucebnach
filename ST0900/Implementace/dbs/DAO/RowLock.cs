namespace dbs.DAO;

public enum RowLock
{
    None,
    ForUpdate,
    ForShare,
    ForKeyShare
}
