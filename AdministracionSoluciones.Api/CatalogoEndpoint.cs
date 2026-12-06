using AdministracionSoluciones.Api.Entities;
using AdministracionSoluciones.Api.Services;

namespace AdministracionSoluciones.Api;

public static class CatalogoEndpoints
{
    public static void MapCatalogoEndpoints(this IEndpointRouteBuilder routes)
    {
        MapCatalogo(routes, "representantes", "Representantes", TipoCatalogo.Representantes);
        MapCatalogo(routes, "estados-solicitud", "Estados de solicitud", TipoCatalogo.Estados);
    }

    private static void MapCatalogo(
        IEndpointRouteBuilder routes, string ruta, string etiqueta, TipoCatalogo tipo)
    {
        var group = routes.MapGroup($"/api/v1/{ruta}")
            .WithTags(etiqueta)
            .RequireAuthorization();

        group.MapGet("", async (int? pagina, CatalogoService service, HttpContext context) =>
        {
            if (pagina is <= 0)
                return Results.BadRequest(new { mensaje = "La página debe ser mayor que cero." });

            var datos = await service.ListarAsync(tipo, pagina ?? 1, context.User.NombreUsuario());
            return Results.Ok(new
            {
                items = datos.Items,
                total = datos.Total,
                pagina = datos.Pagina,
                totalPaginas = Math.Max(1, (int)Math.Ceiling(datos.Total / 10.0))
            });
        }).WithOpenApi();

        group.MapGet("/{id:int:min(1)}", async (int id, CatalogoService service) =>
        {
            var item = await service.ObtenerAsync(tipo, id);
            return item is null
                ? Results.NotFound(new { mensaje = "El registro ya no existe." })
                : Results.Ok(item);
        }).WithOpenApi();

        group.MapPost("", (CatalogoRequest request, CatalogoService service, HttpContext context) =>
            GuardarAsync(service, tipo, request.ToItem(tipo, 0), context, ruta)).WithOpenApi();

        group.MapPut("/{id:int:min(1)}", (int id, CatalogoRequest request, CatalogoService service, HttpContext context) =>
            GuardarAsync(service, tipo, request.ToItem(tipo, id), context, ruta)).WithOpenApi();

        group.MapDelete("/{id:int:min(1)}", (int id, CatalogoService service, HttpContext context) =>
            GuardarAsync(service, tipo, new CatalogoItem { Id = id }, context, ruta, eliminar: true)).WithOpenApi();
    }

    private static async Task<IResult> GuardarAsync(
        CatalogoService service, TipoCatalogo tipo, CatalogoItem item,
        HttpContext context, string ruta, bool eliminar = false)
    {
        var (resultado, estado) = await service.GuardarAsync(
            tipo, item, context.User.NombreUsuario(), eliminar);

        return estado switch
        {
            201 => Results.Created($"/api/v1/{ruta}/{item.Id}", item),
            204 => Results.NoContent(),
            _ => Results.Problem(detail: resultado.Mensaje, statusCode: estado)
        };
    }

    public sealed record CatalogoRequest(string? Nombre, string? Email, string? Identificador)
    {
        public CatalogoItem ToItem(TipoCatalogo tipo, int id) => new()
        {
            Id = id,
            Nombre = Nombre ?? string.Empty,
            Email = tipo == TipoCatalogo.Representantes ? Email ?? string.Empty : string.Empty,
            Identificador = tipo == TipoCatalogo.Estados ? Identificador ?? string.Empty : string.Empty
        };
    }
}
