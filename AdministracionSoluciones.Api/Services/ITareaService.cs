using AdministracionSoluciones.Api.Entities;

namespace AdministracionSoluciones.Api.Services;

public interface ITareaService
{
    Task<IReadOnlyList<UsuarioOpcion>> UsuariosAsync();
    Task<(IReadOnlyList<SolicitudOpcion> Filas, long Cantidad)> ListarSolicitudesAsync(int pagina, int cantidad, string actor);
    Task<SolicitudOpcion?> SolicitudAsync(int id);
    Task<(IReadOnlyList<TareaFila> Filas, long Cantidad)> ListarAsync(int solicitudId, int pagina, int cantidadPorPagina, string actor);
    Task<TareaFila?> ObtenerAsync(int id, int solicitudId, string actor);
    Task<TareaFila> CrearAsync(int solicitudId, TareaDatos datos, string actor);
    Task<bool> EditarAsync(int id, int solicitudId, TareaDatos datos, string actor);
    Task<bool> EliminarAsync(int id, int solicitudId, string actor);
    Task ConsultaAsync(string actor, string elemento);
}
