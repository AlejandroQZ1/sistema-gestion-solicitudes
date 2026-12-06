using System.Data;

namespace AdministracionSoluciones.Api.Repository
{
    public interface IDbConnectionFactory
    {
        IDbConnection CreateConnection();
    }
}
