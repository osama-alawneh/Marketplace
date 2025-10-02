using System.Data;

namespace Marketplace.Data;

public interface IDbConnectionFactory
{
    IDbConnection CreateConnection();
}