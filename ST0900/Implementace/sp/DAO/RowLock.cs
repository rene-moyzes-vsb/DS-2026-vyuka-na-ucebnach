namespace sp.DAO
{
    public enum RowLock
    {
        None,
        ForUpdate,
        ForShare,
        ForKeyShare
    }
}
