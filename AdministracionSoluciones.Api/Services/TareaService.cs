using System.Text;
using AdministracionSoluciones.Api.Entities;
using AdministracionSoluciones.Api.Repository;

namespace AdministracionSoluciones.Api.Services;

public class TareaService : ITareaService
{
    private readonly TareaRepository repositorio;
    private readonly IBitacoraService bitacora;

    public TareaService(TareaRepository repositorio, IBitacoraService bitacora)
    {
        this.repositorio = repositorio;
        this.bitacora = bitacora;
    }

    // Los selectores excluyen las contraseñas y otros datos ajenos a tareas.
    public Task<IReadOnlyList<UsuarioOpcion>> UsuariosAsync() => repositorio.UsuariosAsync();
    public Task<SolicitudOpcion?> SolicitudAsync(int id) => repositorio.SolicitudAsync(id);

    public async Task<(IReadOnlyList<SolicitudOpcion> Filas, long Cantidad)> ListarSolicitudesAsync(
        int pagina, int cantidad, string actor)
    {
        var resultado = await repositorio.ListarSolicitudesAsync(pagina, cantidad);
        await bitacora.RegistrarAsync(actor, "Solicitudes", "El usuario consulta solicitudes");
        return resultado;
    }

    public async Task<(IReadOnlyList<TareaFila> Filas, long Cantidad)> ListarAsync(int solicitudId, int pagina, int cantidadPorPagina, string actor)
    {
        var resultado = await repositorio.ListarAsync(
            solicitudId,
            Math.Max(1, pagina),
            Math.Clamp(cantidadPorPagina, 1, 10));
        await ConsultaAsync(actor, "tareas");
        return resultado;
    }

    // La consulta individual verifica tambien la solicitud propietaria de la tarea.
    public async Task<TareaFila?> ObtenerAsync(int id, int solicitudId, string actor)
    {
        var tarea = await repositorio.ObtenerAsync(id, solicitudId);
        await ConsultaAsync(actor, "tarea");
        return tarea;
    }

    private async Task<Resultado> ValidarDatosAsync(TareaDatos datos)
    {
        var usuarios = await repositorio.UsuariosAsync();
        if (!datos.UsuarioId.HasValue || !usuarios.Any(u => u.Id == datos.UsuarioId))
        {
            return Resultado.Error("Seleccione un usuario existente.", "usuarioId");
        }
        if (datos.Fecha.HasValue && datos.Fecha.Value.Year < 1000)
        {
            return Resultado.Error("La fecha debe pertenecer al año 1000 o posterior.", "fecha");
        }
        if (datos.Horas.HasValue && (datos.Horas < -99999999.99m || datos.Horas > 99999999.99m || decimal.Round(datos.Horas.Value, 2) != datos.Horas))
        {
            return Resultado.Error("Las horas admiten hasta ocho enteros y dos decimales.", "horas");
        }
        if (datos.Descripcion != null && Encoding.UTF8.GetByteCount(datos.Descripcion) > 65535)
        {
            return Resultado.Error("La descripción supera el tamaño admitido.", "descripcion");
        }
        return Resultado.Ok(string.Empty);
    }

    // Las operaciones del repositorio confirman los datos y la bitacora juntos.
    public async Task<TareaFila> CrearAsync(int solicitudId, TareaDatos datos, string actor)
    {
        await ComprobarAsync(datos);
        return await repositorio.CrearAsync(solicitudId, datos, actor);
    }

    public async Task<bool> EditarAsync(int id, int solicitudId, TareaDatos datos, string actor)
    {
        await ComprobarAsync(datos);
        return await repositorio.EditarAsync(id, solicitudId, datos, actor);
    }

    public Task<bool> EliminarAsync(int id, int solicitudId, string actor)
    {
        return repositorio.EliminarAsync(id, solicitudId, actor);
    }

    // La validacion tambien se aplica si otro modulo invoca el servicio directamente.
    private async Task ComprobarAsync(TareaDatos datos)
    {
        var resultado = await ValidarDatosAsync(datos);
        if (!resultado.Exito)
        {
            throw new ValidacionTareaException(resultado.Campo!, resultado.Mensaje);
        }
    }

    public Task ConsultaAsync(string actor, string elemento)
    {
        return bitacora.RegistrarAsync(actor, "Tareas", $"El usuario consulta {elemento}");
    }


}

public sealed class ValidacionTareaException(string campo, string mensaje) : ArgumentException(mensaje)
{
    public string Campo { get; } = campo;
}
