namespace AdministracionSoluciones.Api.Entities
{
    /// <summary>
    /// USR4 - Datos que React envía al crear o editar un usuario (cuerpo JSON del POST y del PUT).
    /// Todo es "string?" para que la API pueda responder 400 con un mensaje claro si falta algo.
    /// </summary>
    public sealed class UsuarioRequest
    {
        public string? NombreUsuario { get; set; }
        public string? NombreCompleto { get; set; }
        public string? Correo { get; set; }

        /// <summary>Requerida al crear. Al editar, si viene vacía se conserva la contraseña actual.</summary>
        public string? Contrasena { get; set; }

        public string? Estado { get; set; }
    }

    /// <summary>USR4 - Cuerpo del PATCH para activar, inactivar o bloquear desde el listado.</summary>
    public sealed class EstadoUsuarioRequest
    {
        public string? Estado { get; set; }
    }

    /// <summary>
    /// USR4 - Lo que la API devuelve de un usuario. NO incluye la contraseña:
    /// la contraseña nunca sale de la API, ni siquiera cifrada.
    /// </summary>
    public sealed record UsuarioRespuesta(
        int Id,
        string NombreUsuario,
        string NombreCompleto,
        string Correo,
        string Estado)
    {
        public static UsuarioRespuesta Desde(Usuario u) =>
            new(u.UsuarioID, u.NombreUsuario, u.NombreCompleto, u.Correo, u.Estado);
    }

    /// <summary>Tipos de error del servicio de usuarios. El endpoint los traduce a códigos HTTP.</summary>
    public enum ErrorUsuario
    {
        Ninguno,      // 200 / 201 / 204
        Validacion,   // 400 Bad Request
        Prohibido,    // 403 Forbidden  (por ejemplo, bloquear o eliminar su propio usuario)
        NoEncontrado, // 404 Not Found
        Conflicto     // 409 Conflict   (usuario repetido o con datos relacionados)
    }

    /// <summary>Resultado de una operación del servicio de usuarios.</summary>
    public sealed record ResultadoUsuario(
        ErrorUsuario Error,
        string Mensaje,
        string? Campo = null,
        UsuarioRespuesta? Usuario = null)
    {
        public bool Exito => Error == ErrorUsuario.Ninguno;

        public static ResultadoUsuario Ok(string mensaje, UsuarioRespuesta? usuario = null) =>
            new(ErrorUsuario.Ninguno, mensaje, null, usuario);

        public static ResultadoUsuario Falla(ErrorUsuario error, string mensaje, string? campo = null) =>
            new(error, mensaje, campo);
    }
}
