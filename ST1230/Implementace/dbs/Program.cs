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
            var members = new MemberDao(database);


            Console.WriteLine("Databáze připojena");


                database.BeginTransaction(IsolationLevel.ReadCommitted);
                Console.WriteLine("Transakce zahajena");


                foreach (var m in members.GetAll())
                    {
                        Console.WriteLine(string.Format("Member: {0}, {1} {2}",m.MemberId,m.FirstName,m.LastName));
                    }


                var selectedM = members.GetById(1, RowLock.ForUpdate);

                Console.WriteLine("Member locked " + selectedM.MemberId.ToString());


                var newM = members.Create("Petr", "Zelený");
                Console.WriteLine(string.Format("Byl vytvořen: {0}, {1} {2}", newM.MemberId, newM.FirstName, newM.LastName));


                var updatedM = members.Update(1, true);
                Console.WriteLine("Member 1 UPDATED");

            Console.WriteLine((members.Delete(newM.MemberId) ? "Member smazán" : "Member nebyl smazán"));


            database.Commit();
                Console.WriteLine("Transakce potvrzena");

            database.Disconnect();

            // throw new BusinessLogicException("Položka nenalezena.");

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
}

    