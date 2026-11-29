using AdministracionSoluciones.Api.Entities;
using Dapper;

namespace AdministracionSoluciones.Api.Repository
{
    /// <summary>Consultas SQL de la tabla "usuarios" (USR1, USR4).</summary>
    public class UsuarioRepository
    {
        private const string Columnas = "UsuarioID, NombreUsuario, NombreCompleto, Correo, Contrasena, Estado, IntentosFallidos";

        private readonly IDbConnectionFactory _dbConnectionFactory;

        public UsuarioRepository(IDbConnectionFactory dbConnectionFactory)
        {
            _dbConnectionFactory = dbConnectionFactory;
        }

        public async Task<Usuario?> GetByNombreUsuarioAsync(string nombreUsuario)
        {
            using (var connection = _dbConnectionFactory.CreateConnection())
            {
                return await connection.QuerySingleOrDefaultAsync<Usuario>(
                    $"SELECT {Columnas} FROM usuarios WHERE NombreUsuario = @NombreUsuario", new { NombreUsuario = nombreUsuario });
            }
        }

        /// <summary>Actualiza solo el estado y los intentos fallidos (login y botones del listado).</summary>
        public async Task<int> UpdateEstadoAsync(int id, string estado, int intentosFallidos)
        {
            using (var connection = _dbConnectionFactory.CreateConnection())
            {
                var sql = "UPDATE usuarios SET Estado = @Estado, IntentosFallidos = @IntentosFallidos WHERE UsuarioID = @Id";
                return await connection.ExecuteAsync(sql, new { Id = id, Estado = estado, IntentosFallidos = intentosFallidos });
            }
        }
    }
}
