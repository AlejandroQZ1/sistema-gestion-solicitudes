using AdministracionSoluciones.Api.Entities;
using AdministracionSoluciones.Api.Services;
using MySqlConnector;

namespace AdministracionSoluciones.Api;

public static class TareaEndpoints
{
    private const int MaximoSolicitudes = 5;
    private const int MaximoTareas = 10;

    public static void MapTareaEndpoints(this IEndpointRouteBuilder routes)
    {
        routes.MapGet("/api/v1/solicitudes", ListarSolicitudesAsync)
            .WithTags("Solicitudes").WithOpenApi();

        var group = routes.MapGroup("/api/v1/solicitudes/{solicitudId:int}/tareas")
            .WithTags("Tareas")
            .RequireAuthorization();

        group.MapGet("", ListarAsync).WithOpenApi();
        group.MapGet("/opciones", OpcionesAsync).WithOpenApi();
        group.MapGet("/{id:int}", ObtenerAsync).WithName("ObtenerTarea").WithOpenApi();
        group.MapPost("", CrearAsync).WithOpenApi();
        group.MapPut("/{id:int}", EditarAsync).WithOpenApi();
        group.MapDelete("/{id:int}", EliminarAsync).WithOpenApi();
    }

    private static async Task<IResult> ListarSolicitudesAsync(
        ITareaService tareas, HttpContext contexto, string? pagina, string? cantidad)
    {
        var errores = LeerPaginacion(pagina, cantidad, MaximoSolicitudes, out var numeroPagina, out var porPagina);
        if (errores.Count > 0)
            return Results.ValidationProblem(errores);

        var resultado = await tareas.ListarSolicitudesAsync(numeroPagina, porPagina, contexto.User.NombreUsuario());
        return Results.Ok(Paginar(resultado.Filas, numeroPagina, porPagina, resultado.Cantidad));
    }

    private static async Task<IResult> ListarAsync(
        int solicitudId, ITareaService tareas, HttpContext contexto, string? pagina, string? cantidad)
    {
        var errores = LeerPaginacion(pagina, cantidad, MaximoTareas, out var numeroPagina, out var porPagina);
        if (errores.Count > 0)
            return Results.ValidationProblem(errores);

        var solicitud = await tareas.SolicitudAsync(solicitudId);
        if (solicitud is null)
            return SolicitudNoEncontrada();

        var resultado = await tareas.ListarAsync(solicitudId, numeroPagina, porPagina, contexto.User.NombreUsuario());
        var respuesta = Paginar(resultado.Filas, numeroPagina, porPagina, resultado.Cantidad);
        return Results.Ok(new { solicitud, tareas = respuesta });
    }

    private static async Task<IResult> OpcionesAsync(int solicitudId, ITareaService tareas, HttpContext contexto)
    {
        var solicitud = await tareas.SolicitudAsync(solicitudId);
        if (solicitud is null)
            return SolicitudNoEncontrada();

        var usuarios = await tareas.UsuariosAsync();
        await tareas.ConsultaAsync(contexto.User.NombreUsuario(), "formulario de tareas");
        return Results.Ok(new { solicitud, usuarios, usuarioId = contexto.User.UsuarioId() });
    }

    private static async Task<IResult> ObtenerAsync(int solicitudId, int id, ITareaService tareas, HttpContext contexto)
    {
        var tarea = await tareas.ObtenerAsync(id, solicitudId, contexto.User.NombreUsuario());
        return tarea is null ? TareaNoEncontrada() : Results.Ok(tarea);
    }

    private static async Task<IResult> CrearAsync(
        int solicitudId, TareaRequest request, ITareaService tareas, HttpContext contexto)
    {
        if (await tareas.SolicitudAsync(solicitudId) is null)
            return SolicitudNoEncontrada();

        try
        {
            var creada = await tareas.CrearAsync(solicitudId, Mapear(request, request.UsuarioId ?? contexto.User.UsuarioId()),
                contexto.User.NombreUsuario());
            return Results.CreatedAtRoute("ObtenerTarea", new { solicitudId, id = creada.Id }, creada);
        }
        catch (ValidacionTareaException error)
        {
            return ErrorDeCampo(error);
        }
        catch (MySqlException error) when (error.ErrorCode == MySqlErrorCode.DuplicateKeyEntry)
        {
            return Results.Conflict(new { mensaje = "La tarea ya existe." });
        }
    }

    private static async Task<IResult> EditarAsync(
        int solicitudId, int id, TareaRequest request, ITareaService tareas, HttpContext contexto)
    {
        try
        {
            return await tareas.EditarAsync(id, solicitudId, Mapear(request, request.UsuarioId), contexto.User.NombreUsuario())
                ? Results.NoContent()
                : TareaNoEncontrada();
        }
        catch (ValidacionTareaException error)
        {
            return ErrorDeCampo(error);
        }
    }

    private static async Task<IResult> EliminarAsync(int solicitudId, int id, ITareaService tareas, HttpContext contexto)
    {
        try
        {
            return await tareas.EliminarAsync(id, solicitudId, contexto.User.NombreUsuario())
                ? Results.NoContent()
                : TareaNoEncontrada();
        }
        catch (MySqlException error) when (error.Number == 1451)
        {
            return Results.Conflict(new { mensaje = "No se puede eliminar un registro con datos relacionados." });
        }
    }

    private static IResult SolicitudNoEncontrada() =>
        Results.NotFound(new { mensaje = "La solicitud indicada no existe." });

    private static IResult TareaNoEncontrada() =>
        Results.NotFound(new { mensaje = "La tarea indicada no existe." });

    private static IResult ErrorDeCampo(ValidacionTareaException error) =>
        Results.ValidationProblem(new Dictionary<string, string[]> { [error.Campo] = [error.Message] });

    private static TareaDatos Mapear(TareaRequest request, int? usuarioId) => new()
    {
        Descripcion = request.Descripcion,
        Fecha = request.Fecha?.Date,
        UsuarioId = usuarioId,
        Horas = request.Horas
    };

    private static Dictionary<string, string[]> LeerPaginacion(
        string? pagina, string? cantidad, int maximo, out int numeroPagina, out int porPagina)
    {
        var errores = new Dictionary<string, string[]>();
        if (!int.TryParse(pagina ?? "1", out numeroPagina) || numeroPagina < 1)
            errores["pagina"] = ["La página debe ser un entero mayor o igual a 1."];
        porPagina = maximo;
        if (cantidad is not null && (!int.TryParse(cantidad, out porPagina) || porPagina < 1 || porPagina > maximo))
            errores["cantidad"] = [$"La cantidad debe ser un entero entre 1 y {maximo}."];
        return errores;
    }

    private static object Paginar<T>(IReadOnlyList<T> datos, int pagina, int cantidadPorPagina, long totalRegistros)
    {
        var totalPaginas = Math.Max(1, (totalRegistros + cantidadPorPagina - 1) / cantidadPorPagina);
        return new { datos, pagina, cantidadPorPagina, totalRegistros, totalPaginas };
    }
}
