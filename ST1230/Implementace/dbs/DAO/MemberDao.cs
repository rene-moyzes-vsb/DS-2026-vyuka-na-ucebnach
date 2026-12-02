using dbs.DTO;
using Npgsql;

namespace dbs.DAO;

public sealed class MemberDao
{
    private readonly Database database;

    public MemberDao(Database database)
    {
        ArgumentNullException.ThrowIfNull(database);
        this.database = database;
    }

    // DAO sdílí spojení a případnou transakci s ostatními DAO.
    public IReadOnlyList<MemberDto> GetAll()
    {
        using var command = new NpgsqlCommand(
            @"
                SELECT member_id, first_name, last_name, registered_at, is_active
                FROM trips.members
                ORDER BY member_id
", database.Connection);

        using var reader = command.ExecuteReader();

        var items = new List<MemberDto>();
        while (reader.Read())
        {
            items.Add(new MemberDto(reader.GetInt32(0), reader.GetString(1), reader.GetString(2), DateOnly.FromDateTime(reader.GetDateTime(3)),reader.GetBoolean(4))) ;
        }

        return items;
    }
    
    public MemberDto? GetById(int member_id, RowLock rowLock = RowLock.None)
    {
        string lockClause = database.GetLockClause(rowLock);

        string sql = @" SELECT member_id, first_name, last_name, registered_at, is_active
               FROM trips.members WHERE member_id = @member_id" + lockClause;

        using var command = new NpgsqlCommand(sql, database.Connection);

        command.Parameters.AddWithValue("member_id", NpgsqlTypes.NpgsqlDbType.Integer, member_id);

        using var reader = command.ExecuteReader();
        return reader.Read() ? new MemberDto(reader.GetInt32(0), reader.GetString(1), reader.GetString(2), DateOnly.FromDateTime(reader.GetDateTime(3)), reader.GetBoolean(4)) : null;
    }
    
    // TODO: INSERT s parametrem pro name a RETURNING id, name.
    public MemberDto Create(string first_name,string last_name)
    {
        //Vzor: odkomentujte tělo a odstraňte NotImplementedException.
        ArgumentNullException.ThrowIfNullOrEmpty(first_name);
        ArgumentNullException.ThrowIfNullOrEmpty(last_name);

        using var command = new NpgsqlCommand(
            @"
                INSERT INTO trips.members
                    (
                        first_name, last_name
                    )
                    VALUES
                    (
                        @first_name, @last_name
                    )
                    RETURNING member_id, first_name, last_name, registered_at, is_active

                ", database.Connection);

        command.Parameters.AddWithValue("first_name", NpgsqlTypes.NpgsqlDbType.Varchar, first_name);
        command.Parameters.AddWithValue("last_name", NpgsqlTypes.NpgsqlDbType.Varchar, last_name);

        using var reader = command.ExecuteReader();
        if (!reader.Read())
        {
            throw new InvalidOperationException("Databáze nevrátila vytvořenou položku.");
        }
        return  new MemberDto(reader.GetInt32(0), reader.GetString(1), reader.GetString(2), DateOnly.FromDateTime(reader.GetDateTime(3)), reader.GetBoolean(4));

    }

    // TODO: UPDATE podle id s RETURNING id, name; při nenalezení vraťte null.
    public MemberDto? Update(int member_id, bool isActive)
    {
        // Vzor: odkomentujte tělo a odstraňte NotImplementedException.
        //ArgumentNullException.ThrowIfNull(id);

        using var command = new NpgsqlCommand(
            @"
                UPDATE trips.members SET is_active = @is_active
                WHERE member_id = @member_id
                RETURNING member_id, first_name, last_name, registered_at, is_active", database.Connection);
        command.Parameters.AddWithValue("member_id", NpgsqlTypes.NpgsqlDbType.Integer, member_id);
        command.Parameters.AddWithValue("is_active", NpgsqlTypes.NpgsqlDbType.Boolean, isActive);

        using var reader = command.ExecuteReader();
        return reader.Read() ? new MemberDto(reader.GetInt32(0), reader.GetString(1), reader.GetString(2), DateOnly.FromDateTime(reader.GetDateTime(3)), reader.GetBoolean(4)) : null;

    }

    // TODO: DELETE podle id; vraťte true pouze při smazání záznamu.
    public bool Delete(int id)
    {
       
        using var command = new NpgsqlCommand(
            "DELETE FROM trips.members WHERE member_id = @id", database.Connection);
        command.Parameters.AddWithValue("id", NpgsqlTypes.NpgsqlDbType.Integer, id);
        return command.ExecuteNonQuery() > 0;
       
    }
}
