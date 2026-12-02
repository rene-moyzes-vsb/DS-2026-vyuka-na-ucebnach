# Přidání cestujícího na výlet

## Účel

Vedoucí přihlásí existujícího aktivního člena na existující výlet. Účast je evidována v tabulce `trips.participants`. Funkce je **návrhem aplikace** nad stávajícím modelem, nikoli popisem již implementovaného API.

## Vstupy a výstupy

- **Vstupy:** identifikátor člena `member_id` a identifikátor výletu `trip_id`.
- **Úspěch:** identifikátor účasti `participant_id` a informace, zda byla vytvořena nová účast, nebo obnovena dřívější.
- **Neúspěch:** srozumitelné oznámení chybějícího či neaktivního člena, neexistujícího výletu, již aktivní účasti nebo chyby uložení.

## Pravidla funkce

1. Oba identifikátory musí být zadány. Člen musí existovat a mít `members.is_active = true`; výlet musí existovat.
2. Pokud účast dosud neexistuje, vloží se záznam s `is_active = true` a `is_leader = false`: přidává se běžný cestující.
3. Pokud účast existuje a je neaktivní, obnoví se nastavením `is_active = true`. Zachová se její `participant_id`, dosavadní role `is_leader`, podíly na výdajích i platby. Obnovení tedy může obnovit i dřívější účast vedoucího; funkce nemění roli.
4. Pokud je účast již aktivní, funkce oznámí, že člen je již přihlášen, a nic nezmění.
5. Funkce nevytváří ani nepřepočítává podíly výdajů a nezaznamenává platby. Stávající podíly a platby obnoveného účastníka se mohou znovu projevit ve vyúčtování.

Podmínka aktivního člena a pravidlo obnovy jsou rozhodnutí tohoto návrhu; samotné schéma je nevynucuje. Neomezuje se datum výletu ani jeho kapacita, protože model takové pravidlo neobsahuje. Přihlášení uživatelů a ověřování oprávnění nejsou součástí výchozího zadání.

## Transakce a souběh

Služba předá požadavek DAO, které řídí jednu databázovou transakci na jednom spojení a provádí dotazy. Po `BEGIN` DAO:

1. Načte člena pomocí `SELECT ... FOR UPDATE`, ověří jeho existenci a aktivitu. Zámek drží až do konce transakce a brání souběžné změně či odstranění tohoto člena.
2. Načte výlet pomocí `SELECT ... FOR KEY SHARE`, čímž do konce transakce chrání jeho existenci a klíč před odstraněním nebo změnou.
3. Načte případnou účast pro danou dvojici pomocí `SELECT ... FOR UPDATE`. Existující řádek podle pravidel výše obnoví, nebo oznámí již aktivní účast; chybějící účast vloží.
4. Při úspěchu provede `COMMIT` a teprve po potvrzení oznámí výsledek. Při zamítnutí nebo chybě provede `ROLLBACK`, pokud je spojení dostupné. Ztráta spojení během `COMMIT` může znamenat neznámý výsledek: aplikace jej nesmí vydávat za úspěch ani předpokládat vrácení změn. Před opakováním je nutné ověřit aktuální stav účasti.

Pořadí zámků je člen → výlet → účast. Stejná operace pro jednoho člena se díky zámku člena serializuje, pokud používá uvedený postup. Případné souběžné zápisy jinými postupy nadále kontroluje databázové omezení `UNIQUE (member_id, trip_id)`; při jeho porušení se transakce vrátí zpět a aplikace oznámí konflikt. Cizí klíče chrání vazby na člena a výlet. Ostatní zapisující operace musí při práci se stejnými záznamy dodržovat kompatibilní pořadí zámků; případný deadlock či jinou databázovou chybu aplikace oznámí a transakci vrátí zpět.

## Diagramy

- [Minispecifikace](pridani-cestujiciho-minispecifikace.md) uvádí číslovaný postup transakce a SQL příkazy.
- [Sekvenční diagram v PlantUML](pridani-cestujiciho-sekvence.puml) zachycuje volajícího, službu, DAO a PostgreSQL včetně větví a hranic transakce. Načítání a zamykání jsou pro přehlednost shrnuty do jednoho kroku; jejich pořadí je popsáno výše.
- [Aktivitní diagram v PlantUML](pridani-cestujiciho-aktivita.puml) zachycuje rozhodování a výsledky funkce.

Soubory lze otevřít v editoru nebo rozšíření podporujícím PlantUML. Datový model je v [trips.dbml](../sample%20project/trips.dbml), autoritativní SQL struktura v [trips.sql](../sample%20project/trips.sql).
