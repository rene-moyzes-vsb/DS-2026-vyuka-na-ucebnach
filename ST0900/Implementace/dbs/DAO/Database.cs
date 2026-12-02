using System.Data;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace dbs.DAO;

public sealed class Database : IDisposable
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

    public void Connect()
    {
        connection.Open();
    } 

    public void BeginTransaction(IsolationLevel isolationLevel = IsolationLevel.ReadCommitted)
    {
        if (transaction is not null)
        {
            throw new InvalidOperationException("Transakce již probíhá.");
        }
        transaction = connection.BeginTransaction(isolationLevel);
    }

    public void Commit()
    {
        var active = RequireTransaction();
        active.Commit();
        transaction = null;
        active.Dispose();
    }

    public void Rollback()
    {
        var active = transaction ?? throw new InvalidOperationException("Transakce neprobíhá.");
        try
        {
            active.Rollback();
        }
        finally
        {
            transaction = null;
            active.Dispose();
        }
    }

    internal NpgsqlTransaction RequireTransaction()
    {
        if (transaction is null || transaction.Connection != connection)
        {
            throw new InvalidOperationException("Operace vyžaduje aktivní transakci na tomto spojení.");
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

    public void Disconnect()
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
