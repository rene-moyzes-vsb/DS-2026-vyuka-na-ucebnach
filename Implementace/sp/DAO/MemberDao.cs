using Npgsql;
using NpgsqlTypes;
using sp.DTO;

namespace sp.DAO
{
    public sealed class MemberDao
    {
        private readonly Database database;

        public MemberDao(Database database)
        {
            ArgumentNullException.ThrowIfNull(database);
            this.database = database;
        }

        public MemberDto Create(string firstName, string lastName)
        {
            ArgumentNullException.ThrowIfNull(firstName);
            ArgumentNullException.ThrowIfNull(lastName);

            using var command = new NpgsqlCommand(
                "INSERT INTO trips.members (first_name, last_name) VALUES (@firstName, @lastName) " +
                "RETURNING member_id, first_name, last_name, registered_at, is_active", database.Connection);
            command.Parameters.AddWithValue("firstName", NpgsqlDbType.Varchar, firstName);
            command.Parameters.AddWithValue("lastName", NpgsqlDbType.Varchar, lastName);
            using var reader = command.ExecuteReader();
            if (!reader.Read())
            {
                throw new InvalidOperationException("The inserted member was not returned by the database.");
            }

            return ReadMember(reader);
        }

        public MemberDto? GetById(int memberId, RowLock rowLock = RowLock.None)
        {
            string lockClause = database.GetLockClause(rowLock);
            using var command = new NpgsqlCommand(
                "SELECT member_id, first_name, last_name, registered_at, is_active " +
                "FROM trips.members WHERE member_id = @memberId" + lockClause, database.Connection);
            command.Parameters.AddWithValue("memberId", NpgsqlDbType.Integer, memberId);
            using var reader = command.ExecuteReader();
            return reader.Read() ? ReadMember(reader) : null;
        }

        public IReadOnlyList<MemberDto> GetAll()
        {
            using var command = new NpgsqlCommand(
                "SELECT member_id, first_name, last_name, registered_at, is_active " +
                "FROM trips.members ORDER BY member_id", database.Connection);
            using var reader = command.ExecuteReader();
            var members = new List<MemberDto>();
            while (reader.Read())
            {
                members.Add(ReadMember(reader));
            }

            return members;
        }

        public MemberDto? Update(int memberId, string firstName, string lastName, bool isActive)
        {
            ArgumentNullException.ThrowIfNull(firstName);
            ArgumentNullException.ThrowIfNull(lastName);

            using var command = new NpgsqlCommand(
                "UPDATE trips.members SET first_name = @firstName, last_name = @lastName, is_active = @isActive " +
                "WHERE member_id = @memberId RETURNING member_id, first_name, last_name, registered_at, is_active", database.Connection);
            command.Parameters.AddWithValue("memberId", NpgsqlDbType.Integer, memberId);
            command.Parameters.AddWithValue("firstName", NpgsqlDbType.Varchar, firstName);
            command.Parameters.AddWithValue("lastName", NpgsqlDbType.Varchar, lastName);
            command.Parameters.AddWithValue("isActive", NpgsqlDbType.Boolean, isActive);
            using var reader = command.ExecuteReader();
            return reader.Read() ? ReadMember(reader) : null;
        }

        public bool Delete(int memberId)
        {
            using var command = new NpgsqlCommand(
                "DELETE FROM trips.members WHERE member_id = @memberId", database.Connection);
            command.Parameters.AddWithValue("memberId", NpgsqlDbType.Integer, memberId);
            return command.ExecuteNonQuery() > 0;
        }

        private static MemberDto ReadMember(NpgsqlDataReader reader)
        {
            return new MemberDto(reader.GetInt32(0), reader.GetString(1), reader.GetString(2),
                reader.GetDateTime(3), reader.GetBoolean(4));
        }
    }
}
