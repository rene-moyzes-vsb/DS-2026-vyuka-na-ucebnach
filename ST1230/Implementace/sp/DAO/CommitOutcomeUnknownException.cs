namespace sp.DAO
{
    public sealed class CommitOutcomeUnknownException : Exception
    {
        public CommitOutcomeUnknownException(Exception innerException)
            : base("Výsledek potvrzení transakce není znám. Před opakováním ověřte stav účasti.", innerException)
        {
        }
    }
}
