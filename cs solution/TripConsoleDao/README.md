# TripConsoleDao

Jednoduchá konzolová aplikace v C# pro přihlášení člena na výlet v PostgreSQL databázi `trips`.
Databázový přístup je oddělený do `ParticipantDao`, který přihlášení i obnovení účasti provádí
v jedné transakci. Při obnovení se zachová původní role účastníka.

## Požadavky

- .NET 9 SDK
- PostgreSQL s vytvořeným schématem `trips`

Schéma vytvoří SQL skript `sample project/trips.sql` v kořeni repozitáře. **Skript nejprve smaže
schéma `trips` včetně jeho dat**, proto jej spouštějte pouze v testovací databázi.

## Spuštění

V PowerShellu nastavte připojovací řetězec a spusťte projekt:

```powershell
$env:TRIPS_CONNECTION_STRING = "Host=localhost;Port=5432;Database=trips;Username=postgres;Password=heslo"
dotnet run --project ".\cs solution\TripConsoleDao\TripConsoleDao.csproj"
```

Aplikace si vyžádá ID člena a výletu. DAO ověří existenci a aktivitu člena i existenci výletu,
poté buď vytvoří účast, obnoví dřívější neaktivní účast, nebo vrátí odpovídající důvod zamítnutí.
Databázové chyby vypíše do standardního chybového výstupu a skončí s nenulovým návratovým kódem.
Pokud se spojení přeruší při potvrzování transakce, ověřte před opakováním stav účasti v databázi.
