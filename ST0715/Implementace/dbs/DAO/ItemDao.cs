using dbs.DTO;
using Npgsql;

namespace dbs.DAO;

public sealed class ItemDao
{
    private readonly Database database;

    public ItemDao(Database database)
    {
        ArgumentNullException.ThrowIfNull(database);
        this.database = database;
    }

    // DAO sdílí spojení a případnou transakci s ostatními DAO.
    public IReadOnlyList<ItemDto> GetAll()
    {
        using var command = new NpgsqlCommand(
            "SELECT id, name FROM public.dbs_items ORDER BY id", database.Connection);
        using var reader = command.ExecuteReader();

        var items = new List<ItemDto>();
        while (reader.Read())
        {
            items.Add(new ItemDto(reader.GetInt32(0), reader.GetString(1)));
        }

        return items;
    }

    public ItemDto? GetById(int id, RowLock rowLock = RowLock.None)
    {
        string lockClause = database.GetLockClause(rowLock);
        using var command = new NpgsqlCommand(
            "SELECT id, name FROM public.dbs_items WHERE id = @id" + lockClause, database.Connection);
        command.Parameters.AddWithValue("id", NpgsqlTypes.NpgsqlDbType.Integer, id);
        using var reader = command.ExecuteReader();
        return reader.Read() ? new ItemDto(reader.GetInt32(0), reader.GetString(1)) : null;
    }

    // TODO: INSERT s parametrem pro name a RETURNING id, name.
    public ItemDto Create(string name)
    {
        /* Vzor: odkomentujte tělo a odstraňte NotImplementedException.
        ArgumentNullException.ThrowIfNull(name);
        using var command = new NpgsqlCommand(
            "INSERT INTO public.dbs_items (name) VALUES (@name) RETURNING id, name", database.Connection);
        command.Parameters.AddWithValue("name", NpgsqlTypes.NpgsqlDbType.Varchar, name);
        using var reader = command.ExecuteReader();
        if (!reader.Read())
        {
            throw new InvalidOperationException("Databáze nevrátila vytvořenou položku.");
        }
        return new ItemDto(reader.GetInt32(0), reader.GetString(1));
        */
        throw new NotImplementedException("Doplňte ItemDao.Create.");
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
        /* Vzor: odkomentujte tělo a odstraňte NotImplementedException.
        using var command = new NpgsqlCommand(
            "DELETE FROM public.dbs_items WHERE id = @id", database.Connection);
        command.Parameters.AddWithValue("id", NpgsqlTypes.NpgsqlDbType.Integer, id);
        return command.ExecuteNonQuery() > 0;
        */
        throw new NotImplementedException("Doplňte ItemDao.Delete.");
    }
}
