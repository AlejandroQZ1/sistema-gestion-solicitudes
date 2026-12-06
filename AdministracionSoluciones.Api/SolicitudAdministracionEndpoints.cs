using AdministracionSoluciones.Api.Entities;
using AdministracionSoluciones.Entities;
using TipoCatalogo = AdministracionSoluciones.Entities.TipoCatalogo;
using AdministracionSoluciones.Services.Abstract;

namespace AdministracionSoluciones.Api;

public static class SolicitudAdministracionEndpoints
{
    private const int PorPagina = 5;

    public static void MapSolicitudAdministracionEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/v1/solicitudes/administracion")
            .WithTags("Administración de solicitudes")
            .RequireAuthorization();

        group.MapGet("", ListarAsync).WithOpenApi();
        group.MapGet("/opciones", OpcionesAsync).WithOpenApi();
        group.MapGet("/{id:int}", ObtenerAsync).WithOpenApi();
        group.MapPost("", CrearAsync).WithOpenApi();
        group.MapPut("/{id:int}", ActualizarAsync).WithOpenApi();
        group.MapDelete("/{id:int}", EliminarAsync).WithOpenApi();
    }

    private static async Task<IResult> ListarAsync(
        int? pagina,
        ISolicitudService service,
        AdministracionSoluciones.Services.Abstract.IBitacoraService bitacora,
        HttpContext context)
    {
        if (pagina is < 1)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["pagina"] = ["La página debe ser mayor o igual a 1."] });

        var resultado = await service.ListarAsync(pagina ?? 1);
        var filas = resultado.Items.Select(SolicitudMapper.ToFila).ToArray();
        var totalPaginas = Math.Max(1, (resultado.Total + PorPagina - 1) / PorPagina);
        await bitacora.RegistrarAsync(
            context.User.NombreUsuario(), "Solicitudes", "Consultar listado desde API");
        return Results.Ok(new SolicitudPagina(filas, resultado.Pagina, PorPagina, resultado.Total, totalPaginas));
    }

    private static async Task<IResult> OpcionesAsync(
        AdministracionSoluciones.Services.CatalogoService catalogos,
        AdministracionSoluciones.Services.Abstract.IBitacoraService bitacora,
        HttpContext context)
    {
        var representantes = await catalogos.ListarTodosAsync(TipoCatalogo.Representantes);
        var estados = await catalogos.ListarTodosAsync(TipoCatalogo.Estados);
        await bitacora.RegistrarAsync(
            context.User.NombreUsuario(), "Solicitudes", "Consultar opciones de formulario desde API");
        return Results.Ok(new SolicitudOpciones(
            representantes.Select(x => new CatalogoOpcion(x.Id, x.Nombre)).ToArray(),
            estados.Select(x => new CatalogoOpcion(x.Id, x.Nombre, x.Identificador)).ToArray()));
    }

    private static async Task<IResult> ObtenerAsync(
        int id,
        ISolicitudService service,
        AdministracionSoluciones.Services.Abstract.IBitacoraService bitacora,
        HttpContext context)
    {
        var solicitud = await service.ObtenerAsync(id);
        if (solicitud is null)
        {
            return Results.NotFound(new { mensaje = "La solicitud indicada no existe." });
        }

        await bitacora.RegistrarAsync(
            context.User.NombreUsuario(),
            "Solicitudes",
            "Consultar detalle desde API",
            new { solicitud.SolicitudID, solicitud.ConsecutivoOficio });

        return Results.Ok(SolicitudMapper.ToFila(solicitud));
    }

    private static async Task<IResult> CrearAsync(
        SolicitudRequest request, ISolicitudService service, HttpContext context)
    {
        var resultado = await service.CrearAsync(SolicitudMapper.ToEntity(request), context.User.NombreUsuario());
        if (!resultado.Exito) return ResultadoError(resultado);
        var creada = resultado.Id.HasValue ? await service.ObtenerAsync(resultado.Id.Value) : null;
        return creada is null
            ? Results.Created("/api/v1/solicitudes/administracion", new { mensaje = resultado.Mensaje })
            : Results.Created($"/api/v1/solicitudes/administracion/{creada.SolicitudID}", new
            {
                mensaje = resultado.Mensaje,
                solicitud = SolicitudMapper.ToFila(creada)
            });
    }

    private static async Task<IResult> ActualizarAsync(
        int id, SolicitudRequest request, ISolicitudService service, HttpContext context)
    {
        var solicitud = SolicitudMapper.ToEntity(request, id);
        var resultado = await service.ActualizarAsync(solicitud, context.User.NombreUsuario());
        return resultado.Exito
            ? Results.Ok(new { mensaje = resultado.Mensaje })
            : ResultadoError(resultado);
    }

    private static async Task<IResult> EliminarAsync(
        int id, ISolicitudService service, HttpContext context)
    {
        var resultado = await service.EliminarAsync(id, context.User.NombreUsuario());
        if (resultado.Exito) return Results.NoContent();
        if (resultado.Mensaje.Contains("relacionados", StringComparison.OrdinalIgnoreCase))
            return Results.Conflict(new { mensaje = resultado.Mensaje });
        return resultado.Mensaje.Contains("no existe", StringComparison.OrdinalIgnoreCase)
            ? Results.NotFound(new { mensaje = resultado.Mensaje })
            : ResultadoError(resultado);
    }

    private static IResult ResultadoError(AdministracionSoluciones.Entities.Resultado resultado)
    {
        if (resultado.Mensaje.StartsWith("Ya existe", StringComparison.OrdinalIgnoreCase))
            return Results.Conflict(new { mensaje = resultado.Mensaje });
        if (resultado.Campo is not null)
            return Results.ValidationProblem(new Dictionary<string, string[]> { [resultado.Campo] = [resultado.Mensaje] });
        if (resultado.Mensaje.StartsWith("No se pudo", StringComparison.OrdinalIgnoreCase))
            return Results.Problem(title: resultado.Mensaje, statusCode: StatusCodes.Status500InternalServerError);
        return Results.ValidationProblem(new Dictionary<string, string[]> { ["solicitud"] = [resultado.Mensaje] });
    }
}
