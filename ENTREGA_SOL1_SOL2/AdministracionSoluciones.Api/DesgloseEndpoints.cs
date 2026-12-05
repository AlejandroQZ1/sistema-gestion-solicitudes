using AdministracionSoluciones.Api.Entities;
using AdministracionSoluciones.Api.Services;
using AdministracionSoluciones.Services.Abstract;

namespace AdministracionSoluciones.Api;

public static class DesgloseEndpoints
{
    public static void MapDesgloseEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/v1/solicitudes/{solicitudId:int}/desgloses")
            .WithTags("Desgloses")
            .RequireAuthorization();

        group.MapGet("", ListarAsync).WithOpenApi();
        group.MapGet("/{id:int}", ObtenerAsync).WithOpenApi();
        group.MapPost("", CrearAsync).WithOpenApi();
        group.MapPut("/{id:int}", ActualizarAsync).WithOpenApi();
        group.MapDelete("/{id:int}", EliminarAsync).WithOpenApi();
    }

    private static async Task<IResult> ListarAsync(
        int solicitudId, ISolicitudService solicitudes, IDesgloseService desgloses, HttpContext context)
    {
        var solicitud = await solicitudes.ObtenerAsync(solicitudId);
        if (solicitud is null) return Results.NotFound(new { mensaje = "La solicitud indicada no existe." });
        var items = await desgloses.GetAllAsync(solicitudId, context.User.NombreUsuario());
        return Results.Ok(new { solicitud = SolicitudMapper.ToFila(solicitud), datos = items.Select(DesgloseMapper.ToFila) });
    }

    private static async Task<IResult> ObtenerAsync(
        int solicitudId, int id, IDesgloseService service, HttpContext context)
    {
        var desglose = await service.GetByIdAsync(id, context.User.NombreUsuario());
        return desglose is null || desglose.SolicitudID != solicitudId
            ? Results.NotFound(new { mensaje = "El desglose indicado no existe para esta solicitud." })
            : Results.Ok(DesgloseMapper.ToFila(desglose));
    }

    private static async Task<IResult> CrearAsync(
        int solicitudId, DesgloseRequest request, ISolicitudService solicitudes,
        IDesgloseService service, HttpContext context)
    {
        var erroresRequeridos = DesgloseMapper.ValidarCamposRequeridos(request);
        if (erroresRequeridos.Count > 0) return Results.ValidationProblem(erroresRequeridos);

        if (await solicitudes.ObtenerAsync(solicitudId) is null)
            return Results.NotFound(new { mensaje = "La solicitud indicada no existe." });

        var resultado = await service.CrearAsync(DesgloseMapper.ToEntity(request, solicitudId), context.User.NombreUsuario());
        if (!resultado.Exito) return Error(resultado);
        var creado = resultado.Id.HasValue ? await service.GetByIdAsync(resultado.Id.Value) : null;
        return creado is null
            ? Results.StatusCode(StatusCodes.Status201Created)
            : Results.Created($"/api/v1/solicitudes/{solicitudId}/desgloses/{creado.DesgloseID}", DesgloseMapper.ToFila(creado));
    }

    private static async Task<IResult> ActualizarAsync(
        int solicitudId, int id, DesgloseRequest request, IDesgloseService service, HttpContext context)
    {
        var existente = await service.GetByIdAsync(id);
        if (existente is null || existente.SolicitudID != solicitudId)
            return Results.NotFound(new { mensaje = "El desglose indicado no existe para esta solicitud." });
        var erroresRequeridos = DesgloseMapper.ValidarCamposRequeridos(request);
        if (erroresRequeridos.Count > 0) return Results.ValidationProblem(erroresRequeridos);
        var resultado = await service.ActualizarAsync(DesgloseMapper.ToEntity(request, solicitudId, id), context.User.NombreUsuario(), solicitudId);
        return resultado.Exito ? Results.NoContent() : Error(resultado);
    }

    private static async Task<IResult> EliminarAsync(
        int solicitudId, int id, IDesgloseService service, HttpContext context)
    {
        var existente = await service.GetByIdAsync(id);
        if (existente is null || existente.SolicitudID != solicitudId)
            return Results.NotFound(new { mensaje = "El desglose indicado no existe para esta solicitud." });
        var resultado = await service.EliminarAsync(id, context.User.NombreUsuario(), solicitudId);
        if (resultado.Exito) return Results.NoContent();
        if (resultado.Mensaje.Contains("datos relacionados", StringComparison.OrdinalIgnoreCase)
            || resultado.Mensaje.Contains("propuesta aprobada", StringComparison.OrdinalIgnoreCase))
            return Results.Conflict(new { mensaje = resultado.Mensaje });
        return Error(resultado);
    }

    private static IResult Error(AdministracionSoluciones.Entities.Resultado resultado)
    {
        if (resultado.Mensaje.StartsWith("Error al", StringComparison.OrdinalIgnoreCase))
            return Results.Problem(title: "No se pudo guardar el desglose por un error interno.", statusCode: StatusCodes.Status500InternalServerError);
        if (resultado.Mensaje.Contains("no existe", StringComparison.OrdinalIgnoreCase))
            return Results.NotFound(new { mensaje = resultado.Mensaje });
        if (resultado.Mensaje.Contains("datos relacionados", StringComparison.OrdinalIgnoreCase)
            || resultado.Mensaje.Contains("propuesta aprobada", StringComparison.OrdinalIgnoreCase))
            return Results.Conflict(new { mensaje = resultado.Mensaje });
        return resultado.Campo is null
            ? Results.ValidationProblem(new Dictionary<string, string[]> { ["desglose"] = [resultado.Mensaje] })
            : Results.ValidationProblem(new Dictionary<string, string[]> { [resultado.Campo] = [resultado.Mensaje] });
    }
}
