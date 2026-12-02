using System.Data;
using dbs.DAO;

namespace dbs;

internal class Program
{
    private static int Main(string[] args)
    {

        try
        {
            using var database = new Database();
            database.Connect();
           

            Console.WriteLine("Připojeno k DB");
            var mDAO = new MemberDao(database);

            database.BeginTransaction(IsolationLevel.ReadCommitted);

            foreach(var m in mDAO.GetAll())
                {
                Console.WriteLine("Member: "+m.FirstName + " " + m.LastName);
                
                };

            var newMember = mDAO.Create("Adam", "Novák");

            Console.WriteLine("New member created: " + newMember.MemberId.ToString());

            database.Commit();

            Console.WriteLine("Transakce dokončena");

    


        }
        catch (Exception ex) 
            {
                Console.WriteLine(ex.ToString());
            }
        
        
            /*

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

            */

            return 1 ;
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
