using Npgsql;
using NpgsqlTypes;
using sp.DTO;

namespace sp.DAO
{
    public sealed class ParticipantDao
    {
        private readonly Database database;

        public ParticipantDao(Database database)
        {
            ArgumentNullException.ThrowIfNull(database);
            this.database = database;
        }

        public ParticipantDto? GetByMemberAndTrip(int memberId, int tripId, RowLock rowLock = RowLock.None)
        {
            string lockClause = database.GetLockClause(rowLock);
            using var command = new NpgsqlCommand(
                "SELECT participant_id, member_id, trip_id, is_active, is_leader " +
                "FROM trips.participants WHERE member_id = @memberId AND trip_id = @tripId" + lockClause,
                database.Connection);
            command.Parameters.AddWithValue("memberId", NpgsqlDbType.Integer, memberId);
            command.Parameters.AddWithValue("tripId", NpgsqlDbType.Integer, tripId);
            using var reader = command.ExecuteReader();
            return reader.Read() ? ReadParticipant(reader) : null;
        }

        internal int CreateTraveller(int memberId, int tripId)
        {
            database.RequireTransaction();
            using var command = new NpgsqlCommand(
                "INSERT INTO trips.participants (member_id, trip_id, is_active, is_leader) " +
                "VALUES (@memberId, @tripId, true, false) RETURNING participant_id", database.Connection);
            command.Parameters.AddWithValue("memberId", NpgsqlDbType.Integer, memberId);
            command.Parameters.AddWithValue("tripId", NpgsqlDbType.Integer, tripId);
            return command.ExecuteScalar() is int id ? id : throw new InvalidOperationException("The participant ID was not returned by the database.");
        }

        internal int Restore(int participantId)
        {
            database.RequireTransaction();
            using var command = new NpgsqlCommand(
                "UPDATE trips.participants SET is_active = true WHERE participant_id = @participantId RETURNING participant_id",
                database.Connection);
            command.Parameters.AddWithValue("participantId", NpgsqlDbType.Integer, participantId);
            return command.ExecuteScalar() is int id ? id : throw new InvalidOperationException("The participant ID was not returned by the database.");
        }

        public ParticipantDto Create(int memberId, int tripId)
        {
            using var command = new NpgsqlCommand(
                "INSERT INTO trips.participants (member_id, trip_id) VALUES (@memberId, @tripId) " +
                "RETURNING participant_id, member_id, trip_id, is_active, is_leader", database.Connection);
            command.Parameters.AddWithValue("memberId", NpgsqlDbType.Integer, memberId);
            command.Parameters.AddWithValue("tripId", NpgsqlDbType.Integer, tripId);
            using var reader = command.ExecuteReader();
            if (!reader.Read())
            {
                throw new InvalidOperationException("The inserted participant was not returned by the database.");
            }

            return ReadParticipant(reader);
        }

        public ParticipantDto? GetById(int participantId, RowLock rowLock = RowLock.None)
        {
            string lockClause = database.GetLockClause(rowLock);
            using var command = new NpgsqlCommand(
                "SELECT participant_id, member_id, trip_id, is_active, is_leader " +
                "FROM trips.participants WHERE participant_id = @participantId" + lockClause, database.Connection);
            command.Parameters.AddWithValue("participantId", NpgsqlDbType.Integer, participantId);
            using var reader = command.ExecuteReader();
            return reader.Read() ? ReadParticipant(reader) : null;
        }

        public IReadOnlyList<ParticipantDto> GetAll()
        {
            using var command = new NpgsqlCommand(
                "SELECT participant_id, member_id, trip_id, is_active, is_leader " +
                "FROM trips.participants ORDER BY participant_id", database.Connection);
            using var reader = command.ExecuteReader();
            var participants = new List<ParticipantDto>();
            while (reader.Read())
            {
                participants.Add(ReadParticipant(reader));
            }

            return participants;
        }

        public ParticipantDto? Update(int participantId, bool isActive, bool isLeader)
        {
            using var command = new NpgsqlCommand(
                "UPDATE trips.participants SET is_active = @isActive, is_leader = @isLeader " +
                "WHERE participant_id = @participantId " +
                "RETURNING participant_id, member_id, trip_id, is_active, is_leader", database.Connection);
            command.Parameters.AddWithValue("participantId", NpgsqlDbType.Integer, participantId);
            command.Parameters.AddWithValue("isActive", NpgsqlDbType.Boolean, isActive);
            command.Parameters.AddWithValue("isLeader", NpgsqlDbType.Boolean, isLeader);
            using var reader = command.ExecuteReader();
            return reader.Read() ? ReadParticipant(reader) : null;
        }

        public bool Delete(int participantId)
        {
            using var command = new NpgsqlCommand(
                "DELETE FROM trips.participants WHERE participant_id = @participantId", database.Connection);
            command.Parameters.AddWithValue("participantId", NpgsqlDbType.Integer, participantId);
            return command.ExecuteNonQuery() > 0;
        }

        private static ParticipantDto ReadParticipant(NpgsqlDataReader reader)
        {
            return new ParticipantDto(reader.GetInt32(0), reader.GetInt32(1), reader.GetInt32(2),
                reader.GetBoolean(3), reader.GetBoolean(4));
        }
    }
}
