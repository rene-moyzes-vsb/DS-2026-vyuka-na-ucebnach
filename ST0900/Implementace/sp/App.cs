using System.Data;
using sp.DAO;
using sp.Services;

namespace sp
{
    public class App
    {
        public static int Main(string[] args)
        {
            string? memberInput;
            string? tripInput;
            if (args.Length == 0)
            {
                Console.Write("ID člena: ");
                memberInput = Console.ReadLine();
                Console.Write("ID výletu: ");
                tripInput = Console.ReadLine();
            }
            else if (args.Length == 2)
            {
                memberInput = args[0];
                tripInput = args[1];
            }
            else
            {
                Console.Error.WriteLine("Použití: sp [<member_id> <trip_id>]");
                return 1;
            }

            if (!int.TryParse(memberInput, out int memberId) || !int.TryParse(tripInput, out int tripId))
            {
                Console.Error.WriteLine("Oba identifikátory musí být celá čísla.");
                return 1;
            }

            try
            {
                int participantId = AddTraveller(memberId, tripId);
                Console.WriteLine($"Účast je aktivní. participant_id: {participantId}");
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

        private static int AddTraveller(int memberId, int tripId)
        {
            using var database = new Database();
            database.Connect();
            var members = new MemberDao(database);
            var trips = new TripDao(database);
            var participants = new ParticipantDao(database);

            database.BeginTransaction(IsolationLevel.ReadCommitted);
            int participantId;
            try
            {
                var member = members.GetById(memberId, RowLock.ForUpdate);
                if (member is null)
                {
                    throw new BusinessLogicException("Člen nenalezen.");
                }
                if (!member.IsActive)
                {
                    throw new BusinessLogicException("Člen není aktivní.");
                }

                if (trips.GetById(tripId, RowLock.ForKeyShare) is null)
                {
                    throw new BusinessLogicException("Výlet nenalezen.");
                }

                var participant = participants.GetByMemberAndTrip(memberId, tripId, RowLock.ForUpdate);
                if (participant is not null)
                {
                    if (participant.IsActive)
                    {
                        throw new BusinessLogicException($"Člen je již přihlášen. participant_id: {participant.ParticipantId}");
                    }

                    participantId = participants.Restore(participant.ParticipantId);
                }
                else
                {
                    participantId = participants.CreateTraveller(memberId, tripId);
                }
            }
            catch (Exception exception)
            {
                try
                {
                    database.Rollback();
                }
                catch (Exception rollbackException)
                {
                    throw new AggregateException("The operation and its rollback both failed.", exception, rollbackException);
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

            return participantId;
        }
    }
}
