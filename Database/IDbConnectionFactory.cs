using System.Data;

namespace MoveIt.Database
{
    public interface IDbConnectionFactory
    {
        IDbConnection CreateConnection();
    }
}
