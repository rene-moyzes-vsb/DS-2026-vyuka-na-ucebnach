# Minispecifikace: přidání cestujícího na výlet

**Vstupy:** `#member_id` a `#trip_id`. **Výstup:** `#participant_id` a informace o vytvoření či obnovení účasti, nebo důvod neúspěchu.

Zápis `#název` označuje parametr nebo proměnnou aplikace, nikoli doslovnou syntaxi PostgreSQL. Transakci a všechny dotazy provádí `ParticipantDAO` na jednom spojení.

1. Pokud některý identifikátor chybí, vrať chybu vstupu bez zahájení transakce.

2. Zahaj transakci s izolační úrovní **READ COMMITTED**:

   ```sql
   BEGIN ISOLATION LEVEL READ COMMITTED;
   ```

3. Načti a uzamkni člena:

   ```sql
   SELECT is_active
   FROM trips.members
   WHERE member_id = #member_id
   FOR UPDATE;
   ```

   Pokud řádek neexistuje nebo `is_active = false`, proveď `ROLLBACK` a vrať odpovídající chybu. Zámek současně zajišťuje, že jiné přidání stejného člena podle tohoto postupu počká na dokončení transakce.

4. Načti a uzamkni výlet:

   ```sql
   SELECT trip_id
   FROM trips.trips
   WHERE trip_id = #trip_id
   FOR KEY SHARE;
   ```

   Pokud řádek neexistuje, proveď `ROLLBACK` a vrať chybu „výlet nenalezen“.

5. Načti a případně uzamkni existující účast:

   ```sql
   SELECT participant_id, is_active
   FROM trips.participants
   WHERE member_id = #member_id AND trip_id = #trip_id
   FOR UPDATE;
   ```

   Pokud řádek existuje, ulož jeho `participant_id` do `#participant_id`. Pokud je účast aktivní, proveď `ROLLBACK` a vrať informaci „člen je již přihlášen“.

6. Pokud účast neexistuje, vlož novou účast běžného cestujícího a ulož vrácené ID do `#participant_id`:

   ```sql
   INSERT INTO trips.participants (member_id, trip_id, is_active, is_leader)
   VALUES (#member_id, #trip_id, true, false)
   RETURNING participant_id;
   ```

   Pokud účast existuje a je neaktivní, obnov ji a ulož vrácené ID do `#participant_id`:

   ```sql
   UPDATE trips.participants
   SET is_active = true
   WHERE participant_id = #participant_id
   RETURNING participant_id;
   ```

   Obnovení zachová původní roli `is_leader` i historii podílů a plateb. Účast dřívějšího vedoucího se tedy obnoví jako účast vedoucího.

7. Proveď `COMMIT`. Teprve po potvrzení vrať `#participant_id` a informaci, zda byla účast vytvořena, nebo obnovena.

8. Při databázové chybě nebo konfliktu unikátní dvojice `(member_id, trip_id)` se pokus o `ROLLBACK` a oznam chybu. Pokud se během `COMMIT` ztratí spojení, výsledek může být neznámý; před opakováním ověř stav účasti.

Funkce nevytváří ani nepřepočítává podíly na výdajích a nevkládá platby. Související [sekvenční diagram](pridani-cestujiciho-sekvence.puml) jednotlivé dotazy pro přehlednost shrnuje do jednoho kroku.
