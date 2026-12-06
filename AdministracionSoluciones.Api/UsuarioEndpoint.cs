using AdministracionSoluciones.Api.Entities;
using AdministracionSoluciones.Api.Services;

namespace AdministracionSoluciones.Api;

/// <summary>
/// USR4 - Servicios REST del mantenimiento de usuarios.
/// Sigue el mismo patrón del ejemplo del profesor (PersonaEndpoint): un grupo de rutas,
/// un método por operación y respuestas con códigos HTTP.
/// Todas las rutas exigen un token JWT válido (RequireAuthorization).
///
///   GET    /api/v1/usuarios?pagina=1&cantidad=10   listado paginado        200 / 400 / 401
///   GET    /api/v1/usuarios/{id}                   un usuario              200 / 404
///   POST   /api/v1/usuarios                        crear                   201 / 400 / 409
///   PUT    /api/v1/usuarios/{id}                   actualizar              200 / 400 / 403 / 404 / 409
///   PATCH  /api/v1/usuarios/{id}/estado            activar/inactivar/bloq. 200 / 400 / 403 / 404
///   DELETE /api/v1/usuarios/{id}                   eliminar                204 / 403 / 404 / 409
/// </summary>
public static class UsuarioEndpoints
{
    private const int MaximoPorPagina = 10;

    public static void MapUsuarioEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/v1/usuarios")
            .WithTags("Usuarios")
            .RequireAuthorization();

        group.MapGet("", ListarAsync).WithName("ListarUsuarios").WithOpenApi();
        group.MapGet("/{id:int}", ObtenerAsync).WithName("ObtenerUsuario").WithOpenApi();
        group.MapPost("", CrearAsync).WithName("CrearUsuario").WithOpenApi();
        group.MapPut("/{id:int}", ActualizarAsync).WithName("ActualizarUsuario").WithOpenApi();
        group.MapPatch("/{id:int}/estado", CambiarEstadoAsync).WithName("CambiarEstadoUsuario").WithOpenApi();
        group.MapDelete("/{id:int}", EliminarAsync).WithName("EliminarUsuario").WithOpenApi();
    }

    private static async Task<IResult> ListarAsync(
        IUsuarioService usuarios, HttpContext contexto, string? pagina, string? cantidad)
    {
        // 400 si la página o la cantidad no son válidas.
        var errores = LeerPaginacion(pagina, cantidad, out var numeroPagina, out var porPagina);
        if (errores.Count > 0)
            return Results.ValidationProblem(errores);

        var (filas, total) = await usuarios.ListarAsync(numeroPagina, porPagina, contexto.User.NombreUsuario());
        var totalPaginas = Math.Max(1, (total + porPagina - 1) / porPagina);

        // Mismo formato de paginación que usa el resto de la API (TAR1).
        return Results.Ok(new
        {
            datos = filas,
            pagina = numeroPagina,
            cantidadPorPagina = porPagina,
            totalRegistros = total,
            totalPaginas
        });
    }

    private static async Task<IResult> ObtenerAsync(int id, IUsuarioService usuarios, HttpContext contexto)
    {
        var usuario = await usuarios.ObtenerAsync(id, contexto.User.NombreUsuario());
        return usuario is null ? NoEncontrado() : Results.Ok(usuario);
    }

    private static async Task<IResult> CrearAsync(UsuarioRequest datos, IUsuarioService usuarios, HttpContext contexto)
    {
        var resultado = await usuarios.CrearAsync(datos, contexto.User.NombreUsuario());
        if (!resultado.Exito)
            return Error(resultado);

        // REST: 201 Created + encabezado Location + el recurso creado (como en el ejemplo del profesor).
        return Results.CreatedAtRoute("ObtenerUsuario", new { id = resultado.Usuario!.Id }, resultado.Usuario);
    }

    private static async Task<IResult> ActualizarAsync(
        int id, UsuarioRequest datos, IUsuarioService usuarios, HttpContext contexto)
    {
        var resultado = await usuarios.ActualizarAsync(id, datos, contexto.User.UsuarioId(), contexto.User.NombreUsuario());
        return resultado.Exito ? Results.Ok(resultado.Usuario) : Error(resultado);
    }

    private static async Task<IResult> CambiarEstadoAsync(
        int id, EstadoUsuarioRequest datos, IUsuarioService usuarios, HttpContext contexto)
    {
        var resultado = await usuarios.CambiarEstadoAsync(id, datos.Estado, contexto.User.UsuarioId(), contexto.User.NombreUsuario());
        return resultado.Exito ? Results.Ok(new { mensaje = resultado.Mensaje, usuario = resultado.Usuario }) : Error(resultado);
    }

    private static async Task<IResult> EliminarAsync(int id, IUsuarioService usuarios, HttpContext contexto)
    {
        var resultado = await usuarios.EliminarAsync(id, contexto.User.UsuarioId(), contexto.User.NombreUsuario());

        // REST: 204 No Content cuando se elimina (no hay nada que devolver).
        return resultado.Exito ? Results.NoContent() : Error(resultado);
    }

    // ---------- AYUDAS ----------

    /// <summary>Traduce el error del servicio al código HTTP que corresponde.</summary>
    private static IResult Error(ResultadoUsuario resultado)
    {
        var errores = resultado.Campo is null
            ? null
            : new Dictionary<string, string[]> { [resultado.Campo] = [resultado.Mensaje] };

        return resultado.Error switch
        {
            ErrorUsuario.Validacion => Results.ValidationProblem(errores!, detail: resultado.Mensaje),
            ErrorUsuario.Prohibido => Problema(StatusCodes.Status403Forbidden, resultado.Mensaje, errores),
            ErrorUsuario.NoEncontrado => Problema(StatusCodes.Status404NotFound, resultado.Mensaje, errores),
            ErrorUsuario.Conflicto => Problema(StatusCodes.Status409Conflict, resultado.Mensaje, errores),
            _ => Results.Problem(statusCode: StatusCodes.Status500InternalServerError)
        };
    }

    private static IResult Problema(int codigo, string mensaje, Dictionary<string, string[]>? errores) =>
        Results.Problem(
            statusCode: codigo,
            detail: mensaje,
            extensions: errores is null ? null : new Dictionary<string, object?> { ["errors"] = errores });

    private static IResult NoEncontrado() =>
        Results.Problem(statusCode: StatusCodes.Status404NotFound, detail: "El usuario indicado no existe.");

    private static Dictionary<string, string[]> LeerPaginacion(
        string? pagina, string? cantidad, out int numeroPagina, out int porPagina)
    {
        var errores = new Dictionary<string, string[]>();
        if (!int.TryParse(pagina ?? "1", out numeroPagina) || numeroPagina < 1)
            errores["pagina"] = ["La página debe ser un entero mayor o igual a 1."];

        porPagina = MaximoPorPagina;
        if (cantidad is not null && (!int.TryParse(cantidad, out porPagina) || porPagina < 1 || porPagina > MaximoPorPagina))
            errores["cantidad"] = [$"La cantidad debe ser un entero entre 1 y {MaximoPorPagina}."];

        return errores;
    }
}
