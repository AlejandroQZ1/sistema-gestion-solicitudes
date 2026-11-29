using System.Security.Claims;

namespace AdministracionSoluciones.Api;

public static class ClaimsPrincipalExtensions
{
    public static int UsuarioId(this ClaimsPrincipal principal) =>
        int.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public static string NombreUsuario(this ClaimsPrincipal principal)
    {
        return principal.Identity!.Name!;
    }
}
