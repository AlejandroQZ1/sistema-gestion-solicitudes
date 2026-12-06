using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using AdministracionSoluciones.Api.Services;
using Microsoft.IdentityModel.Tokens;

namespace AdministracionSoluciones.Api;

public sealed record SesionJwt(string Emisor, string Audiencia, SigningCredentials Firma, TimeSpan Duracion);

public static class SesionEndpoints
{
    public static void MapSesionEndpoints(this IEndpointRouteBuilder routes)
    {
        routes.MapPost("/api/v1/sesion", IniciarAsync)
            .AllowAnonymous()
            .WithTags("Sesión")
            .WithOpenApi();
    }

    private static async Task<IResult> IniciarAsync(
        Credenciales datos, ILoginService login, SesionJwt jwt)
    {
        var errores = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(datos.NombreUsuario))
            errores["nombreUsuario"] = ["Indique el usuario."];
        if (string.IsNullOrEmpty(datos.Contrasena))
            errores["contrasena"] = ["Indique la contraseña."];
        if (errores.Count > 0)
            return Results.ValidationProblem(errores, detail: "Usuario y/o contraseña incorrectos.");

        var usuario = await login.IniciarSesionAsync(datos.NombreUsuario, datos.Contrasena);
        if (usuario is null)
            return Results.Problem(statusCode: 401, detail: "Usuario y/o contraseña incorrectos.");

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, usuario.UsuarioID.ToString()),
            new Claim(ClaimTypes.Name, usuario.NombreUsuario)
        };
        var token = new JwtSecurityToken(jwt.Emisor, jwt.Audiencia, claims,
            expires: DateTime.UtcNow.Add(jwt.Duracion), signingCredentials: jwt.Firma);

        return Results.Ok(new
        {
            token = new JwtSecurityTokenHandler().WriteToken(token),
            usuario = new { id = usuario.UsuarioID, usuario.NombreUsuario, usuario.NombreCompleto }
        });
    }

    private sealed record Credenciales(string? NombreUsuario, string? Contrasena);
}
