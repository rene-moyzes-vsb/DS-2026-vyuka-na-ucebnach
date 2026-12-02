# dbs: výuková kostra databázové aplikace

Samostatný konzolový projekt pro výuku C# a PostgreSQL. Předpokládá znalost základů C#, SQL a práce s příkazovou řádkou. `Item` je záměrně jednoduchý ukázkový objekt, nikoli součást databáze výletů. Používejte vlastní výukovou databázi, nikoli produkční data.

## Co je připraveno

- `DTO/ItemDto.cs` přenáší ID a název položky. `DAO/ItemDao.cs` obsahuje funkční `GetAll` a `GetById` se zámky; `Create`, `Update` a `Delete` záměrně vyvolávají `NotImplementedException`. Pro jejich vyzkoušení odkomentujte vzor uvnitř metody a odstraňte její `throw`.
- `DAO/Database.cs` spravuje jedno spojení a nejvýše jednu aktivní transakci; DAO jej sdílejí stejně jako v projektu `sp`. `new Database()` načte konfiguraci z JSON; `new Database(connectionString)` používá předaný řetězec bez čtení souboru. Spojení se v obou případech otevře až voláním `Connect()`.
- `Program.cs` obsahuje funkční příklad `check`: zamkne existující položku, ověří ji a potvrdí transakci. Příklad zatím nic nemění; místo TODO slouží pro doplnění vlastních pravidel a zápisů. `list` vypíše položky, ale netestuje CRUD metody.
- `schema.sql` vytvoří tabulku `public.dbs_items` a dva řádky. Použijte jej pouze v nové výukové databázi; existující tabulku nemaže.

## Spuštění

1. Nainstalujte .NET SDK podporující `net10.0`, spusťte PostgreSQL a ve vlastní výukové databázi proveďte `dbs\schema.sql`. Uživatel musí mít potřebná oprávnění.
2. Zkopírujte `dbs\appsettings.example.json` do `dbs\appsettings.json` a upravte `ConnectionStrings:Database`. Při sestavení se JSON zkopíruje do výstupní složky; při publikování ho musíte umístit vedle aplikace ručně. Soubor může obsahovat nešifrované heslo: nepředávejte jej dál a používejte jen výukové údaje. V Gitu je ignorován. Program čte pouze JSON; proměnné prostředí a dřívější User Secrets pro `dbs` již nenačítá ani nemaže.
3. V Visual Studiu nastavte `dbs` jako spouštěný projekt. Bez argumentů aplikace přijme příkaz `list` nebo `check` a u `check` se zeptá na ID. V terminálu použijte:

   ```powershell
   dotnet run --project .\dbs\dbs.csproj
   ```

   Alternativně předejte argumenty: `dotnet run --project .\dbs\dbs.csproj -- list` nebo `dotnet run --project .\dbs\dbs.csproj -- check 1`. Projekt má vlastní konfiguraci oddělenou od `sp`.

## Zadání pro studenty

1. Projděte `schema.sql`, DTO a implementaci `GetAll`. Vysvětlete, proč se spojení, příkaz i reader uvolňují a proč DAO vrací DTO místo otevřeného readeru.
2. Prostudujte `GetById(int id, RowLock rowLock)`: používá parametrizovaný `SELECT`, při nenalezení vrací `null` a pro zámek vyžaduje aktivní transakci.
3. Doplňte `Create(string name)`: pomocí `INSERT ... RETURNING id, name` vraťte skutečně uložený řádek včetně ID přiděleného databází. Nezadávejte ID sami.
4. Doplňte `Update(int id, string name)`: změňte název pomocí `UPDATE ... RETURNING id, name`; vraťte `null`, pokud ID neexistuje.
5. Doplňte `Delete(int id)`: pomocí `DELETE` a `ExecuteNonQuery()` vraťte `true` jen tehdy, když byl řádek smazán; pro neexistující ID vraťte `false`.
6. Rozšiřte `Program.cs` nebo vytvořte testy a ověřte každou metodu. Zkontrolujte prázdný seznam, existující i neexistující ID, vytvoření, aktualizaci a smazání, opakované smazání a názvy obsahující apostrof. Ověřte též chování při porušení `NOT NULL` či délky názvu a chyby spojení; chyby nezaměňujte za úspěšný výsledek.
7. Až vše funguje, nahraďte ukázkový DTO, SQL a tabulku modelem své úlohy. Pokud budete potřebovat několik zápisů jako jedinou operaci, proveďte je v transakci na jednom spojení; zvažte potřebné zámky a rollback.

Pro vstupní hodnoty vždy používejte SQL parametry, ne spojování řetězců. Například po vytvoření příkazu:

```csharp
command.Parameters.AddWithValue("id", NpgsqlTypes.NpgsqlDbType.Integer, id);
```

V SQL této ukázky pak použijte `WHERE id = @id`. Pro název obdobně použijte parametr `@name` typu `NpgsqlDbType.Varchar`. Při `RETURNING` přečtěte vrácený řádek před uzavřením readeru. Databázové výjimky nezachytávejte jen proto, abyste vrátili `null` nebo `false`: tyto hodnoty zde znamenají pouze nenalezený záznam.

## Transakce a zámky v PostgreSQL

`CheckItem` v `Program.cs` ukazuje stejný postup jako `AddTraveller` v `sp`: začít transakci READ COMMITTED, číst přes DAO na společném spojení, případně provést zápisy, při chybě vrátit transakci a teprve po `Commit` vrátit výsledek. Zámky existují do konce transakce. `Database` a její spojení nesdílejte současně mezi vlákny; pro souběžné operace použijte samostatné instance. DAO `Create`, `Update` a `Delete` jsou nízkoúrovňové a samy nevynucují obchodní pravidla.

- **`FOR UPDATE`** uzamkne vybraný existující řádek proti souběžné změně, smazání i konfliktním řádkovým zámkům až do konce transakce. Použijte jej, když rozhodnutí závisí na aktuálním stavu řádku, který jiná transakce nesmí změnit.
- **`FOR KEY SHARE`** je slabší: chrání existující řádek před smazáním a změnou klíče používaného pro cizí klíče, ale umožňuje souběžně měnit běžné neklíčové sloupce. Hodí se pro ověření, že odkazovaný výlet nezmizí; nehodí se pro ochranu hodnoty `is_active`.
- Zámek `SELECT ... FOR UPDATE` nezamkne neexistující řádek. Při souběžném vkládání jsou důležité unikátní omezení v databázi a vhodný postup koordinace, například zámek existujícího nadřazeného řádku v `sp`.

Při chybě před commitem kód zkusí rollback a oznámí i případné selhání rollbacku. Při chybě během commitu může být výsledek nejistý; před opakováním ověřte stav databáze. Vzor `check` pouze čte, ale při doplnění zápisů je toto upozornění zásadní. Příklady CRUD v komentářích je nutné aktivovat a otestovat, například pro existující a chybějící ID i hodnotu s apostrofem.
