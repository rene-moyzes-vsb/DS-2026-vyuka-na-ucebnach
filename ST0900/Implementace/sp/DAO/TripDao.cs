using Npgsql;
using NpgsqlTypes;
using sp.DTO;

namespace sp.DAO
{
    public sealed class TripDao
    {
        private readonly Database database;

        public TripDao(Database database)
        {
            ArgumentNullException.ThrowIfNull(database);
            this.database = database;
        }

        public TripDto Create(string name, DateOnly startsOn, DateOnly endsOn, decimal? expectedCost)
        {
            ArgumentNullException.ThrowIfNull(name);

            using var command = new NpgsqlCommand(
                "INSERT INTO trips.trips (name, starts_on, ends_on, expected_cost) " +
                "VALUES (@name, @startsOn, @endsOn, @expectedCost) " +
                "RETURNING trip_id, name, starts_on, ends_on, expected_cost", database.Connection);
            AddValues(command, name, startsOn, endsOn, expectedCost);
            using var reader = command.ExecuteReader();
            if (!reader.Read())
            {
                throw new InvalidOperationException("The inserted trip was not returned by the database.");
            }

            return ReadTrip(reader);
        }

        public TripDto? GetById(int tripId, RowLock rowLock = RowLock.None)
        {
            string lockClause = database.GetLockClause(rowLock);
            using var command = new NpgsqlCommand(
                "SELECT trip_id, name, starts_on, ends_on, expected_cost " +
                "FROM trips.trips WHERE trip_id = @tripId" + lockClause, database.Connection);
            command.Parameters.AddWithValue("tripId", NpgsqlDbType.Integer, tripId);
            using var reader = command.ExecuteReader();
            return reader.Read() ? ReadTrip(reader) : null;
        }

        public IReadOnlyList<TripDto> GetAll()
        {
            using var command = new NpgsqlCommand(
                "SELECT trip_id, name, starts_on, ends_on, expected_cost " +
                "FROM trips.trips ORDER BY trip_id", database.Connection);
            using var reader = command.ExecuteReader();
            var trips = new List<TripDto>();
            while (reader.Read())
            {
                trips.Add(ReadTrip(reader));
            }

            return trips;
        }

        public TripDto? Update(int tripId, string name, DateOnly startsOn, DateOnly endsOn, decimal? expectedCost)
        {
            ArgumentNullException.ThrowIfNull(name);

            using var command = new NpgsqlCommand(
                "UPDATE trips.trips SET name = @name, starts_on = @startsOn, ends_on = @endsOn, " +
                "expected_cost = @expectedCost WHERE trip_id = @tripId " +
                "RETURNING trip_id, name, starts_on, ends_on, expected_cost", database.Connection);
            command.Parameters.AddWithValue("tripId", NpgsqlDbType.Integer, tripId);
            AddValues(command, name, startsOn, endsOn, expectedCost);
            using var reader = command.ExecuteReader();
            return reader.Read() ? ReadTrip(reader) : null;
        }

        public bool Delete(int tripId)
        {
            using var command = new NpgsqlCommand(
                "DELETE FROM trips.trips WHERE trip_id = @tripId", database.Connection);
            command.Parameters.AddWithValue("tripId", NpgsqlDbType.Integer, tripId);
            return command.ExecuteNonQuery() > 0;
        }

        private static void AddValues(NpgsqlCommand command, string name, DateOnly startsOn, DateOnly endsOn, decimal? expectedCost)
        {
            command.Parameters.AddWithValue("name", NpgsqlDbType.Varchar, name);
            command.Parameters.AddWithValue("startsOn", NpgsqlDbType.Date, startsOn);
            command.Parameters.AddWithValue("endsOn", NpgsqlDbType.Date, endsOn);
            command.Parameters.AddWithValue("expectedCost", NpgsqlDbType.Numeric, (object?)expectedCost ?? DBNull.Value);
        }

        private static TripDto ReadTrip(NpgsqlDataReader reader)
        {
            return new TripDto(reader.GetInt32(0), reader.GetString(1), reader.GetFieldValue<DateOnly>(2),
                reader.GetFieldValue<DateOnly>(3), reader.IsDBNull(4) ? null : reader.GetDecimal(4));
        }
    }
}
