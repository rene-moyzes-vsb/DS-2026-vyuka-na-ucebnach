using System.Data;
using Microsoft.Extensions.Configuration;
using Npgsql;
using sp.DAO;

public class Database : IDisposable
{
    private readonly NpgsqlConnection connection;
    private NpgsqlTransaction? transaction;

    public Database() : this(LoadConnectionString())
    {
    }

    public Database(string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        connection = new NpgsqlConnection(connectionString);
    }

    private static string LoadConnectionString()
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json")
            .Build();
        string? connectionString = configuration.GetConnectionString("Database");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("ConnectionStrings:Database musí být nastaven v appsettings.json.");
        }

        return connectionString;
    }

    internal NpgsqlConnection Connection => connection;

    public void BeginTransaction(IsolationLevel isolationLevel = IsolationLevel.ReadCommitted)
    {
        if (transaction is not null)
        {
            throw new InvalidOperationException("A transaction is already active on this database connection.");
        }

        transaction = connection.BeginTransaction(isolationLevel);
    }

    public void Commit()
    {
        var activeTransaction = RequireTransaction();
        activeTransaction.Commit();
        transaction = null;
        activeTransaction.Dispose();
    }

    public void Rollback()
    {
        var activeTransaction = transaction ?? throw new InvalidOperationException("No transaction is active.");
        try
        {
            activeTransaction.Rollback();
        }
        finally
        {
            transaction = null;
            activeTransaction.Dispose();
        }
    }

    internal NpgsqlTransaction RequireTransaction()
    {
        if (transaction is null || transaction.Connection != connection)
        {
            throw new InvalidOperationException("An active transaction is required on this database connection.");
        }

        return transaction;
    }

    internal string GetLockClause(RowLock rowLock)
    {
        string clause = rowLock switch
        {
            RowLock.None => "",
            RowLock.ForUpdate => " FOR UPDATE",
            RowLock.ForShare => " FOR SHARE",
            RowLock.ForKeyShare => " FOR KEY SHARE",
            _ => throw new ArgumentOutOfRangeException(nameof(rowLock))
        };

        if (rowLock != RowLock.None)
        {
            RequireTransaction();
        }

        return clause;
    }

    public void Connect()
    {
        Console.WriteLine("Connecting to the database...");
        connection.Open();

    }

    public void Disconnect()
    {
        Console.WriteLine("Disconnecting from the database...");
        try
        {
            if (transaction is not null)
            {
                Rollback();
            }
        }
        finally
        {
            connection.Close();
        }
    }

    public void Dispose()
    {
        try
        {
            if (transaction is not null)
            {
                Rollback();
            }
        }
        finally
        {
            connection.Dispose();
        }
    }
}
