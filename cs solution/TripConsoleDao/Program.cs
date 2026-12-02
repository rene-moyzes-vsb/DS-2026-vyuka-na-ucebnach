using System.Globalization;
using Npgsql;
using TripConsoleDao;

var connectionString = Environment.GetEnvironmentVariable("TRIPS_CONNECTION_STRING");
if (string.IsNullOrWhiteSpace(connectionString))
{
    Console.Error.WriteLine("Nastavte proměnnou prostředí TRIPS_CONNECTION_STRING.");
    return 1;
}

if (!TryReadId("ID člena: ", out var memberId) ||
    !TryReadId("ID výletu: ", out var tripId))
{
    Console.Error.WriteLine("ID musí být kladné celé číslo.");
    return 1;
}

try
{
    var dao = new ParticipantDao(connectionString);
    var result = await dao.AddParticipantAsync(memberId, tripId);

    switch (result.Status)
    {
        case ParticipantAdditionStatus.Created:
            Console.WriteLine($"Účast byla vytvořena (ID: {result.ParticipantId}).");
            break;
        case ParticipantAdditionStatus.Reactivated:
            Console.WriteLine($"Dřívější účast byla obnovena (ID: {result.ParticipantId}).");
            break;
        case ParticipantAdditionStatus.MemberNotFound:
            Console.WriteLine("Člen nebyl nalezen.");
            break;
        case ParticipantAdditionStatus.MemberInactive:
            Console.WriteLine("Člen není aktivní.");
            break;
        case ParticipantAdditionStatus.TripNotFound:
            Console.WriteLine("Výlet nebyl nalezen.");
            break;
        case ParticipantAdditionStatus.AlreadyActive:
            Console.WriteLine("Člen je již na výlet přihlášen.");
            break;
        default:
            throw new InvalidOperationException($"Neznámý výsledek: {result.Status}.");
    }

    return result.Status is ParticipantAdditionStatus.Created or ParticipantAdditionStatus.Reactivated
        ? 0
        : 1;
}
catch (NpgsqlException exception)
{
    Console.Error.WriteLine($"Databázová operace selhala: {exception.Message}");
    Console.Error.WriteLine(
        "Pokud chyba nastala při potvrzování transakce, výsledek může být neznámý; před opakováním ověřte stav účasti.");
    return 1;
}

static bool TryReadId(string prompt, out int id)
{
    Console.Write(prompt);
    return int.TryParse(Console.ReadLine(), NumberStyles.None, CultureInfo.InvariantCulture, out id)
        && id > 0;
}
