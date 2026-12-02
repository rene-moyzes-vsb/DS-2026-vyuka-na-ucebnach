using System.Data;
using dbs.DAO;

namespace dbs;

internal class Program
{
    private static int Main(string[] args)
    {
        if (args.Length == 1 && args[0] == "--help")
        {
            Console.WriteLine("Použití: dbs [list | check <id>]");
            return 0;
        }

        string? action;
        string? idInput = null;
        if (args.Length == 0)
        {
            Console.Write("Operace (list = výpis, check = transakční kontrola): ");
            action = Console.ReadLine();
            if (action == "check")
            {
                Console.Write("ID položky: ");
                idInput = Console.ReadLine();
            }
        }
        else if (args.Length == 1)
        {
            action = args[0];
        }
        else if (args.Length == 2)
        {
            action = args[0];
            idInput = args[1];
        }
        else
        {
            Console.Error.WriteLine("Použití: dbs [list | check <id>]");
            return 1;
        }

        int id = 0;
        if (action == "check" && !int.TryParse(idInput, out id))
        {
            Console.Error.WriteLine("ID položky musí být celé číslo.");
            return 1;
        }
        if ((action != "list" || idInput is not null) && action != "check")
        {
            Console.Error.WriteLine("Použití: dbs [list | check <id>]");
            return 1;
        }

        try
        {
            using var database = new Database();
            database.Connect();
            var items = new ItemDao(database);
            if (action == "list")
            {
                var result = items.GetAll();
                foreach (var item in result)
                {
                    Console.WriteLine($"{item.Id}: {item.Name}");
                }
                Console.WriteLine($"Počet záznamů: {result.Count}");
            }
            else
            {
                int resultId = CheckItem(database, items, id);
                Console.WriteLine($"Položka nalezena. id: {resultId}");
            }
            return 0;
        }
        catch (CommitOutcomeUnknownException exception)
        {
            Console.Error.WriteLine(exception.Message);
            Console.Error.WriteLine(exception.InnerException);
            return 1;
        }
        catch (BusinessLogicException exception)
        {
            Console.Error.WriteLine(exception.Message);
            return 1;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine($"Operace selhala: {exception}");
            return 1;
        }
    }

    private static int CheckItem(Database database, ItemDao items, int id)
    {
        database.BeginTransaction(IsolationLevel.ReadCommitted);
        int resultId;
        try
        {
            var item = items.GetById(id, RowLock.ForUpdate);
            if (item is null)
            {
                throw new BusinessLogicException("Položka nenalezena.");
            }

            // TODO: Zde doplňte další kontroly a zápisy pomocí DAO se stejnou instancí Database.
            resultId = item.Id;
        }
        catch (Exception exception)
        {
            try
            {
                database.Rollback();
            }
            catch (Exception rollbackException)
            {
                throw new AggregateException("Operace i rollback selhaly.", exception, rollbackException);
            }
            throw;
        }

        try
        {
            database.Commit();
        }
        catch (Exception exception)
        {
            try
            {
                database.Rollback();
            }
            catch (Exception rollbackException)
            {
                throw new CommitOutcomeUnknownException(new AggregateException(exception, rollbackException));
            }
            throw new CommitOutcomeUnknownException(exception);
        }
        return resultId;
    }
}
