using Microsoft.AspNetCore.Diagnostics;
using System.Text.Json;
using AdministracionSoluciones.Api.Services;
using Microsoft.AspNetCore.Http.Metadata;

namespace AdministracionSoluciones.Api;

public sealed class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is BadHttpRequestException { StatusCode: StatusCodes.Status400BadRequest } badRequest)
        {
            var path = (badRequest.InnerException as JsonException)?.Path;
            var campo = path is { Length: > 2 } ? path[2..] : "cuerpo";
            await Results.ValidationProblem(new Dictionary<string, string[]>
            {
                [campo] = ["El formato del dato no es válido."]
            }).ExecuteAsync(httpContext);
            return true;
        }

        logger.LogError(
            exception,
            "Error no controlado. TraceId: {TraceId}",
            httpContext.TraceIdentifier);

        var endpoint = httpContext.Features.Get<IExceptionHandlerFeature>()?.Endpoint;
        var modulo = endpoint?.Metadata.GetMetadata<ITagsMetadata>()?.Tags.FirstOrDefault();
        if (modulo is not null)
        {
            var bitacora = httpContext.RequestServices.GetRequiredService<IBitacoraService>();
            await bitacora.RegistrarAsync(httpContext.User.Identity?.Name ?? "sistema", modulo, "Error técnico",
                new { Tipo = exception.GetType().Name, Referencia = httpContext.TraceIdentifier });
        }

        httpContext.Response.StatusCode =
            StatusCodes.Status500InternalServerError;

        await Results.Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Error interno del servidor",
                detail: "Ocurrió un error inesperado al procesar la solicitud.",
                extensions: new Dictionary<string, object?>
                {
                    ["traceId"] = httpContext.TraceIdentifier
                })
            .ExecuteAsync(httpContext);

        return true;
    }
}
