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

            var membersDao = new MembersDao(database);
            
            database.BeginTransaction(IsolationLevel.ReadCommitted);
            Console.WriteLine("Transakce započata");


            var nm = membersDao.Create("František", "Holého");
            Console.WriteLine("Member Created");

            foreach (var m in membersDao.GetAll())
            {
                Console.WriteLine(string.Format("Member:  {0} {1} {2}", m.FirstName, m.LastName, m.MemberId));
            }

            nm = membersDao.GetById(nm.MemberId, RowLock.ForUpdate);
            Console.WriteLine("Member Locked");


            Console.WriteLine(membersDao.Delete(nm.MemberId)?"Member byl smazán":"Member nebyl smazán");


            database.Commit();
            Console.WriteLine("Transakce dokončena");
            return 0;
        }

        catch (Exception exception)
        {
            Console.Error.WriteLine($"Operace selhala: {exception}");
            return 1;
        }
    }

}
