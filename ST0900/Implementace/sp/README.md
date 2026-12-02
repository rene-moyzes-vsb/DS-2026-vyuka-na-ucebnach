# Konfigurace databáze

Bezparametrický konstruktor `new Database()` čte připojovací řetězec pouze z povinného `appsettings.json` ve výstupní složce. Alternativně `new Database(connectionString)` používá předaný řetězec a konfiguraci nečte. Ve složce projektu vytvořte `sp\appsettings.json` podle `sp\appsettings.example.json` a nastavte v něm `ConnectionStrings:Database` pro svoji databázi. Soubor se při sestavení kopíruje do výstupní složky. Stávající lokální soubor zkontrolujte: jeho hodnota se může lišit od dříve používaných User Secrets nebo proměnných prostředí, které se již nenačítají.

`appsettings.json` je vyloučen z Gitu, ale jeho obsah včetně případného hesla není šifrován a dostupné jsou i kopie ve výstupních složkách. Používejte pouze výukové přihlašovací údaje a soubory chraňte. Při publikování se konfigurace automaticky nekopíruje; chcete-li spustit publikovanou aplikaci, zabezpečený `appsettings.json` musíte umístit vedle ní ručně. Pro produkci je vhodnější správce tajemství.

Dříve uložené User Secrets se touto změnou nemažou; identifikátor projektu zůstává zachován pro jejich případnou správu.

# Práce se členy

`MemberDto` obsahuje data člena; `MemberDao` provádí CRUD nad existující tabulkou `trips.members`. Nejdříve je třeba otevřít připojení pomocí `Database.Connect()` a po práci ho uvolnit:

```csharp
using sp.DAO;

using var database = new Database();
database.Connect();
var members = new MemberDao(database);
var member = members.Create("Jan", "Novák");
var updated = members.Update(member.MemberId, member.FirstName, member.LastName, false);
var all = members.GetAll();
```

`Create` používá databázové výchozí hodnoty registrace a aktivity. `RegisteredAt` je čas UTC. `GetById` a `Update` vracejí `null`, pokud člen neexistuje, a `Delete` vrací `false`. `Delete` člena skutečně smaže; pokud na něj odkazují účastníci, databáze může smazání odmítnout. Pro deaktivaci použijte `Update` s `isActive: false`. Chyby databáze se předávají volajícímu.

# Výlety a účastníci

`TripDao` a `ParticipantDao` používají stejné otevřené `Database` jako `MemberDao` a nabízejí `Create`, `GetById`, `GetAll`, `Update` a `Delete`. Pro neexistující záznam vrací `GetById` a `Update` hodnotu `null`, `Delete` hodnotu `false`. Výjimky databáze, včetně porušení cizích klíčů nebo unikátnosti účasti, se předávají volajícímu.

```csharp
var trips = new TripDao(database);
var trip = trips.Create("Výlet", new DateOnly(2027, 5, 1), new DateOnly(2027, 5, 2), null);
var participants = new ParticipantDao(database);
var participant = participants.Create(member.MemberId, trip.TripId);
var leader = participants.Update(participant.ParticipantId, isActive: true, isLeader: true);
```

Datum výletu je typu `DateOnly`; očekávaná cena je volitelný `decimal`. Nový účastník používá databázové výchozí hodnoty aktivity a role. `Update` účastníka mění pouze aktivitu a roli: člena ani výlet nelze přeřadit, protože by se tím změnil význam existujících plateb nebo podílů výdajů. `Delete` maže skutečný záznam a databáze jej může kvůli navazujícím záznamům odmítnout.

# Přidání cestujícího

Spusťte z kořenové složky řešení `dotnet run --project .\sp\sp.csproj` a zadejte ID člena a výletu do konzole. Alternativně lze předat argumenty `-- 1 2`. Aplikace vypíše ID vytvořené nebo obnovené účasti, případně důvod neúspěchu. Úspěch má návratový kód 0, chyba 1.

`App` řídí pravidla a transakci READ COMMITTED, jednotlivé dotazy provádějí `MemberDao`, `TripDao` a `ParticipantDao`. Všechna DAO používají společnou instanci `Database`, takže všechny dotazy pracují na stejném spojení. Při úspěchu operace vrací ID účasti; očekávané zamítnutí popisuje výjimka `BusinessLogicException` a transakce se vrátí zpět. Již aktivní účast odmítne a neaktivní obnoví včetně její původní role a historie. Operace nevytváří podíly ani platby. Při chybě během potvrzení transakce může být výsledek neznámý: před opakováním ověřte stav účasti v databázi. Přímé metody `ParticipantDao.Create` a `Update` tuto obchodní logiku neprovádějí.

Metody `GetById` a `ParticipantDao.GetByMemberAndTrip` umožňují volit `RowLock.None`, `ForUpdate`, `ForShare` nebo `ForKeyShare`. Výchozí volba je bez zámku. Zamykací dotaz vyžaduje aktivní transakci spravovanou stejnou instancí `Database`, např. `database.BeginTransaction()` a následně `members.GetById(id, RowLock.ForUpdate)`. Pouze po úspěšné práci volejte `database.Commit()`, při chybě nebo zamítnutí `database.Rollback()`. Nedokončenou transakci `Disconnect` a `Dispose` vrátí zpět. Druhou transakci nelze zahájit, dokud první neskončí. Výjimka při commitu může znamenat neznámý výsledek; nespoléhejte na to, že opakování je bezpečné. Spojení ani transakci nesdílejte souběžně mezi operacemi; pro souběžné požadavky použijte samostatné instance `Database`.
