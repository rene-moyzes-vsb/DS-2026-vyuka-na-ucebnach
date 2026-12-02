using dbs.DTO;
using Npgsql;

namespace dbs.DAO;

public sealed class MembersDao
{
    private readonly Database database;

    public MembersDao(Database database)
    {
        ArgumentNullException.ThrowIfNull(database);
        this.database = database;
    }

    // DAO sdílí spojení a případnou transakci s ostatními DAO.
    public IReadOnlyList<MemberDto> GetAll()
    {
        using var command = new NpgsqlCommand(
            @"
                SELECT 
                     member_id,
                     first_name,
                     last_name,
                     registered_at,
                     is_active
                 FROM trips.members
                 ORDER BY member_id

        ", database.Connection);

        using var reader = command.ExecuteReader();

        var items = new List<MemberDto>();
        while (reader.Read())
        {
            items.Add(new MemberDto(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                DateOnly.FromDateTime(reader.GetDateTime(3)),
                reader.GetBoolean(4)
                ));
        }

        return items;
    }

    public MemberDto? GetById(int id, RowLock rowLock = RowLock.None)
    {
        string lockClause = database.GetLockClause(rowLock);
        string sql = @"SELECT 
                 member_id,
                 first_name,
                 last_name,
                 registered_at,
                 is_active
            FROM trips.members 
            WHERE member_id = @id" + lockClause;

        using var command = new NpgsqlCommand(sql
           , database.Connection);
       
        command.Parameters.AddWithValue("id", NpgsqlTypes.NpgsqlDbType.Integer, id);
        using var reader = command.ExecuteReader();

        return reader.Read() ? new MemberDto(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                DateOnly.FromDateTime(reader.GetDateTime(3)),
                reader.GetBoolean(4)
                ) : null;
    }

    // TODO: INSERT s parametrem pro name a RETURNING id, name.
    public MemberDto Create(string first_name, string last_name)
    {
        /* Vzor: odkomentujte tělo a odstraňte NotImplementedException.*/
        ArgumentNullException.ThrowIfNullOrWhiteSpace(first_name);
        ArgumentNullException.ThrowIfNullOrWhiteSpace(last_name);

        using var command = new NpgsqlCommand(
            @"INSERT INTO trips.members
                (
                 first_name,
                 last_name
                )
                VALUES
                (@first_name,@last_name)
               RETURNING
                 member_id,
                 first_name,
                 last_name,
                 registered_at,
                 is_active
            "
, database.Connection);
        command.Parameters.AddWithValue("first_name", NpgsqlTypes.NpgsqlDbType.Varchar, first_name);
        command.Parameters.AddWithValue("last_name", NpgsqlTypes.NpgsqlDbType.Varchar, last_name);
        
        using var reader = command.ExecuteReader();
        
        if (!reader.Read())
        {
            throw new InvalidOperationException("Databáze nevrátila vytvořenou položku.");
        }

        return new MemberDto(
        reader.GetInt32(0),
        reader.GetString(1),
        reader.GetString(2),
        DateOnly.FromDateTime(reader.GetDateTime(3)),
        reader.GetBoolean(4)
        );
   
    }

    // TODO: UPDATE podle id s RETURNING id, name; při nenalezení vraťte null.
    public ItemDto? Update(int id, string name)
    {
        /* Vzor: odkomentujte tělo a odstraňte NotImplementedException.
        ArgumentNullException.ThrowIfNull(name);
        using var command = new NpgsqlCommand(
            "UPDATE public.dbs_items SET name = @name WHERE id = @id RETURNING id, name", database.Connection);
        command.Parameters.AddWithValue("id", NpgsqlTypes.NpgsqlDbType.Integer, id);
        command.Parameters.AddWithValue("name", NpgsqlTypes.NpgsqlDbType.Varchar, name);
        using var reader = command.ExecuteReader();
        return reader.Read() ? new ItemDto(reader.GetInt32(0), reader.GetString(1)) : null;
        */
        throw new NotImplementedException("Doplňte ItemDao.Update.");
    }

    // TODO: DELETE podle id; vraťte true pouze při smazání záznamu.
    public bool Delete(int id)
    {
        // Vzor: odkomentujte tělo a odstraňte NotImplementedException.

        using var command = new NpgsqlCommand(
            "DELETE FROM trips.members WHERE member_id = @id", database.Connection);
        command.Parameters.AddWithValue("id", NpgsqlTypes.NpgsqlDbType.Integer, id);
        return command.ExecuteNonQuery() == 1;
        
    }
}
