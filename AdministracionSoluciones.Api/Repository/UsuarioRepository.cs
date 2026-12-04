using AdministracionSoluciones.Api.Entities;
using Dapper;

namespace AdministracionSoluciones.Api.Repository
{
    /// <summary>
    /// Consultas SQL de la tabla "usuarios" con Dapper (USR1 y USR4).
    /// Todas las consultas usan parámetros (@Nombre), nunca texto concatenado, para evitar inyección SQL.
    /// </summary>
    public class UsuarioRepository
    {
        private const string Columnas = "UsuarioID, NombreUsuario, NombreCompleto, Correo, Contrasena, Estado, IntentosFallidos";

        private readonly IDbConnectionFactory _dbConnectionFactory;

        public UsuarioRepository(IDbConnectionFactory dbConnectionFactory)
        {
            _dbConnectionFactory = dbConnectionFactory;
        }

        // ---------- USR1 (login) ----------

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

        // ---------- USR4 (mantenimiento de usuarios) ----------

        /// <summary>
        /// Devuelve una página del listado y el total de registros.
        /// Igual que el ejemplo del profesor (GetPageAsync), pero en MySQL se pagina con LIMIT / OFFSET.
        /// </summary>
        public async Task<(IReadOnlyList<Usuario> Filas, long Total)> GetPageAsync(int pagina, int cantidad)
        {
            const string sql = @"
                SELECT COUNT(*) FROM usuarios;

                SELECT UsuarioID, NombreUsuario, NombreCompleto, Correo, Estado, IntentosFallidos
                FROM usuarios
                ORDER BY NombreUsuario
                LIMIT @Cantidad OFFSET @Desde;";

            using (var connection = _dbConnectionFactory.CreateConnection())
            using (var resultado = await connection.QueryMultipleAsync(sql, new
            {
                Cantidad = cantidad,
                Desde = (pagina - 1) * cantidad
            }))
            {
                var total = await resultado.ReadSingleAsync<long>();
                var filas = (await resultado.ReadAsync<Usuario>()).AsList();
                return (filas, total);
            }
        }

        public async Task<Usuario?> GetByIdAsync(int id)
        {
            using (var connection = _dbConnectionFactory.CreateConnection())
            {
                return await connection.QuerySingleOrDefaultAsync<Usuario>(
                    $"SELECT {Columnas} FROM usuarios WHERE UsuarioID = @Id", new { Id = id });
            }
        }

        /// <summary>Indica si ya existe OTRO usuario con ese nombre de usuario (sin contar al usuario excluirId).</summary>
        public async Task<bool> ExisteNombreUsuarioAsync(string nombreUsuario, int excluirId)
        {
            using (var connection = _dbConnectionFactory.CreateConnection())
            {
                var cantidad = await connection.ExecuteScalarAsync<int>(
                    "SELECT COUNT(*) FROM usuarios WHERE NombreUsuario = @NombreUsuario AND UsuarioID <> @Id",
                    new { NombreUsuario = nombreUsuario, Id = excluirId });
                return cantidad > 0;
            }
        }

        /// <summary>Inserta el usuario y devuelve el Id generado por MySQL.</summary>
        public async Task<int> InsertAsync(Usuario usuario)
        {
            using (var connection = _dbConnectionFactory.CreateConnection())
            {
                var sql = @"INSERT INTO usuarios (NombreUsuario, NombreCompleto, Correo, Contrasena, Estado, IntentosFallidos)
                            VALUES (@NombreUsuario, @NombreCompleto, @Correo, @Contrasena, @Estado, @IntentosFallidos);
                            SELECT LAST_INSERT_ID();";
                return await connection.ExecuteScalarAsync<int>(sql, usuario);
            }
        }

        public async Task<int> UpdateAsync(Usuario usuario)
        {
            using (var connection = _dbConnectionFactory.CreateConnection())
            {
                var sql = @"UPDATE usuarios
                            SET NombreUsuario = @NombreUsuario, NombreCompleto = @NombreCompleto, Correo = @Correo,
                                Contrasena = @Contrasena, Estado = @Estado, IntentosFallidos = @IntentosFallidos
                            WHERE UsuarioID = @UsuarioID";
                return await connection.ExecuteAsync(sql, usuario);
            }
        }

        public async Task<int> DeleteAsync(int id)
        {
            using (var connection = _dbConnectionFactory.CreateConnection())
            {
                return await connection.ExecuteAsync("DELETE FROM usuarios WHERE UsuarioID = @Id", new { Id = id });
            }
        }

        /// <summary>
        /// Un usuario "ha sido asignado" si tiene tareas a su nombre (tareas.UsuarioID).
        /// En ese caso no se puede eliminar.
        /// </summary>
        public async Task<bool> TieneDatosRelacionadosAsync(int id)
        {
            using (var connection = _dbConnectionFactory.CreateConnection())
            {
                var cantidad = await connection.ExecuteScalarAsync<int>(
                    "SELECT COUNT(*) FROM tareas WHERE UsuarioID = @Id", new { Id = id });
                return cantidad > 0;
            }
        }
    }
}
