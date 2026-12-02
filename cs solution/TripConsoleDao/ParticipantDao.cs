using System.Data;
using Npgsql;

namespace TripConsoleDao;

public sealed class ParticipantDao
{
    private readonly string _connectionString;

    public ParticipantDao(string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        _connectionString = connectionString;
    }

    public async Task<ParticipantAdditionResult> AddParticipantAsync(
        int memberId,
        int tripId,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(memberId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(tripId);

        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var transaction = await connection.BeginTransactionAsync(
            IsolationLevel.ReadCommitted,
            cancellationToken);

        await using (var command = new NpgsqlCommand(
            """
            SELECT is_active
            FROM trips.members
            WHERE member_id = @member_id
            FOR UPDATE;
            """,
            connection,
            transaction))
        {
            command.Parameters.AddWithValue("member_id", memberId);
            var isActive = await command.ExecuteScalarAsync(cancellationToken);

            if (isActive is null)
            {
                await transaction.RollbackAsync(cancellationToken);
                return new ParticipantAdditionResult(ParticipantAdditionStatus.MemberNotFound);
            }

            if (isActive is not true)
            {
                await transaction.RollbackAsync(cancellationToken);
                return new ParticipantAdditionResult(ParticipantAdditionStatus.MemberInactive);
            }
        }

        await using (var command = new NpgsqlCommand(
            """
            SELECT trip_id
            FROM trips.trips
            WHERE trip_id = @trip_id
            FOR KEY SHARE;
            """,
            connection,
            transaction))
        {
            command.Parameters.AddWithValue("trip_id", tripId);
            var existingTripId = await command.ExecuteScalarAsync(cancellationToken);

            if (existingTripId is null)
            {
                await transaction.RollbackAsync(cancellationToken);
                return new ParticipantAdditionResult(ParticipantAdditionStatus.TripNotFound);
            }
        }

        int? participantId = null;
        var isParticipantActive = false;

        await using (var command = new NpgsqlCommand(
            """
            SELECT participant_id, is_active
            FROM trips.participants
            WHERE member_id = @member_id AND trip_id = @trip_id
            FOR UPDATE;
            """,
            connection,
            transaction))
        {
            command.Parameters.AddWithValue("member_id", memberId);
            command.Parameters.AddWithValue("trip_id", tripId);

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            if (await reader.ReadAsync(cancellationToken))
            {
                participantId = reader.GetInt32(0);
                isParticipantActive = reader.GetBoolean(1);
            }
        }

        if (participantId.HasValue && isParticipantActive)
        {
            await transaction.RollbackAsync(cancellationToken);
            return new ParticipantAdditionResult(ParticipantAdditionStatus.AlreadyActive);
        }

        if (participantId.HasValue)
        {
            await using var command = new NpgsqlCommand(
                """
                UPDATE trips.participants
                SET is_active = true
                WHERE participant_id = @participant_id
                RETURNING participant_id;
                """,
                connection,
                transaction);
            command.Parameters.AddWithValue("participant_id", participantId.Value);

            var reactivatedId = await command.ExecuteScalarAsync(cancellationToken)
                ?? throw new InvalidOperationException("Obnovená účast nevrátila své ID.");

            await transaction.CommitAsync(cancellationToken);
            return new ParticipantAdditionResult(
                ParticipantAdditionStatus.Reactivated,
                (int)reactivatedId);
        }

        await using (var command = new NpgsqlCommand(
            """
            INSERT INTO trips.participants (member_id, trip_id, is_active, is_leader)
            VALUES (@member_id, @trip_id, true, false)
            RETURNING participant_id;
            """,
            connection,
            transaction))
        {
            command.Parameters.AddWithValue("member_id", memberId);
            command.Parameters.AddWithValue("trip_id", tripId);

            var createdId = await command.ExecuteScalarAsync(cancellationToken)
                ?? throw new InvalidOperationException("Nová účast nevrátila své ID.");

            await transaction.CommitAsync(cancellationToken);
            return new ParticipantAdditionResult(
                ParticipantAdditionStatus.Created,
                (int)createdId);
        }
    }
}
