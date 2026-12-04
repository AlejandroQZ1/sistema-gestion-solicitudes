using AdministracionSoluciones.Api.Entities;

namespace AdministracionSoluciones.Api.Services
{
    /// <summary>USR4 - Reglas de negocio de la administración de usuarios.</summary>
    public interface IUsuarioService
    {
        Task<(IReadOnlyList<UsuarioRespuesta> Filas, long Total)> ListarAsync(int pagina, int cantidad, string actor);
        Task<UsuarioRespuesta?> ObtenerAsync(int id, string actor);
        Task<ResultadoUsuario> CrearAsync(UsuarioRequest datos, string actor);
        Task<ResultadoUsuario> ActualizarAsync(int id, UsuarioRequest datos, int idSesion, string actor);
        Task<ResultadoUsuario> CambiarEstadoAsync(int id, string? estado, int idSesion, string actor);
        Task<ResultadoUsuario> EliminarAsync(int id, int idSesion, string actor);
    }
}
