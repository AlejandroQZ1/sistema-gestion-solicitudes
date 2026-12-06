using System.Net.Mail;
using AdministracionSoluciones.Api.Entities;
using AdministracionSoluciones.Api.Repository;

namespace AdministracionSoluciones.Api.Services
{
    /// <summary>
    /// USR4 - Reglas de negocio de la administración de usuarios.
    /// Aquí van las validaciones, el cifrado de la contraseña y la bitácora.
    /// El endpoint solo traduce el resultado a un código HTTP; el repositorio solo ejecuta SQL.
    /// </summary>
    public class UsuarioService : IUsuarioService
    {
        private const string Modulo = "Usuarios";
        public const string MensajeDatosRelacionados = "No se puede eliminar un registro con datos relacionados.";

        private readonly UsuarioRepository _usuarioRepository;
        private readonly ICifradoService _cifradoService;
        private readonly IBitacoraService _bitacoraService;

        public UsuarioService(UsuarioRepository usuarioRepository, ICifradoService cifradoService, IBitacoraService bitacoraService)
        {
            _usuarioRepository = usuarioRepository;
            _cifradoService = cifradoService;
            _bitacoraService = bitacoraService;
        }

        // ---------- CONSULTAS ----------

        public async Task<(IReadOnlyList<UsuarioRespuesta> Filas, long Total)> ListarAsync(int pagina, int cantidad, string actor)
        {
            var (filas, total) = await _usuarioRepository.GetPageAsync(pagina, cantidad);

            // Bitácora de consulta: solo el texto, sin JSON.
            await _bitacoraService.RegistrarAsync(actor, Modulo, "El usuario consulta usuarios");
            return (filas.Select(UsuarioRespuesta.Desde).ToList(), total);
        }

        public async Task<UsuarioRespuesta?> ObtenerAsync(int id, string actor)
        {
            var usuario = await _usuarioRepository.GetByIdAsync(id);
            await _bitacoraService.RegistrarAsync(actor, Modulo, "El usuario consulta un usuario");
            return usuario is null ? null : UsuarioRespuesta.Desde(usuario);
        }

        // ---------- CREAR ----------

        public async Task<ResultadoUsuario> CrearAsync(UsuarioRequest datos, string actor)
        {
            var usuario = Limpiar(datos);

            // Al crear, la contraseña es obligatoria.
            if (string.IsNullOrWhiteSpace(datos.Contrasena))
            {
                return Validacion("La contraseña es requerida.", "contrasena");
            }

            var error = await ValidarAsync(usuario, datos.Contrasena, excluirId: 0);
            if (error is not null)
            {
                return error;
            }

            // La contraseña se guarda cifrada con AES-GCM 256. Nunca se guarda en texto plano.
            usuario.Contrasena = _cifradoService.Cifrar(datos.Contrasena);
            usuario.IntentosFallidos = 0;
            usuario.UsuarioID = await _usuarioRepository.InsertAsync(usuario);

            // Bitácora de creación: JSON del registro nuevo, SIN la contraseña.
            await _bitacoraService.RegistrarAsync(actor, Modulo, "Crear", BitacoraService.DatosUsuario(usuario));

            return ResultadoUsuario.Ok(
                $"El usuario \"{usuario.NombreUsuario}\" se creó correctamente.",
                UsuarioRespuesta.Desde(usuario));
        }

        // ---------- ACTUALIZAR ----------

        public async Task<ResultadoUsuario> ActualizarAsync(int id, UsuarioRequest datos, int idSesion, string actor)
        {
            var actual = await _usuarioRepository.GetByIdAsync(id);
            if (actual is null)
            {
                return NoEncontrado();
            }

            var nuevo = Limpiar(datos);
            nuevo.UsuarioID = id;

            var error = await ValidarAsync(nuevo, datos.Contrasena, excluirId: id);
            if (error is not null)
            {
                return error;
            }

            // Nadie puede dejarse a sí mismo fuera del sistema.
            if (id == idSesion && nuevo.Estado != EstadosUsuario.Activo)
            {
                return ResultadoUsuario.Falla(ErrorUsuario.Prohibido, "No puede inactivar ni bloquear su propio usuario.", "estado");
            }

            var anterior = BitacoraService.DatosUsuario(actual);

            // Si la contraseña viene vacía, se conserva la actual (ya cifrada).
            nuevo.Contrasena = string.IsNullOrWhiteSpace(datos.Contrasena)
                ? actual.Contrasena
                : _cifradoService.Cifrar(datos.Contrasena);

            // Al reactivar un usuario se reinician sus intentos fallidos de login.
            nuevo.IntentosFallidos = nuevo.Estado == EstadosUsuario.Activo && actual.Estado != EstadosUsuario.Activo
                ? 0
                : actual.IntentosFallidos;

            await _usuarioRepository.UpdateAsync(nuevo);

            // Bitácora de actualización: JSON anterior y JSON nuevo, sin contraseña.
            await _bitacoraService.RegistrarAsync(actor, Modulo, "Actualizar", new
            {
                Anterior = anterior,
                Actual = BitacoraService.DatosUsuario(nuevo)
            });

            return ResultadoUsuario.Ok(
                $"El usuario \"{nuevo.NombreUsuario}\" se actualizó correctamente.",
                UsuarioRespuesta.Desde(nuevo));
        }

        // ---------- ACTIVAR / INACTIVAR / BLOQUEAR DESDE EL LISTADO ----------

        public async Task<ResultadoUsuario> CambiarEstadoAsync(int id, string? estado, int idSesion, string actor)
        {
            var usuario = await _usuarioRepository.GetByIdAsync(id);
            if (usuario is null)
            {
                return NoEncontrado();
            }

            estado = estado?.Trim();
            if (string.IsNullOrEmpty(estado) || !EstadosUsuario.Todos.Contains(estado))
            {
                return Validacion("El estado debe ser Activo, Inactivo o Bloqueado.", "estado");
            }

            if (id == idSesion && estado != EstadosUsuario.Activo)
            {
                return ResultadoUsuario.Falla(ErrorUsuario.Prohibido, "No puede inactivar ni bloquear su propio usuario.", "estado");
            }

            var anterior = BitacoraService.DatosUsuario(usuario);
            if (estado == EstadosUsuario.Activo && usuario.Estado != EstadosUsuario.Activo)
            {
                usuario.IntentosFallidos = 0;
            }
            usuario.Estado = estado;

            await _usuarioRepository.UpdateEstadoAsync(usuario.UsuarioID, usuario.Estado, usuario.IntentosFallidos);
            await _bitacoraService.RegistrarAsync(actor, Modulo, "Cambio de estado", new
            {
                Anterior = anterior,
                Actual = BitacoraService.DatosUsuario(usuario)
            });

            return ResultadoUsuario.Ok(
                $"El usuario \"{usuario.NombreUsuario}\" ahora está {estado.ToLower()}.",
                UsuarioRespuesta.Desde(usuario));
        }

        // ---------- ELIMINAR ----------

        public async Task<ResultadoUsuario> EliminarAsync(int id, int idSesion, string actor)
        {
            var usuario = await _usuarioRepository.GetByIdAsync(id);
            if (usuario is null)
            {
                return NoEncontrado();
            }

            if (id == idSesion)
            {
                return ResultadoUsuario.Falla(ErrorUsuario.Prohibido, "No puede eliminar su propio usuario.");
            }

            // Solo se puede eliminar si no ha sido asignado (no tiene tareas).
            if (await _usuarioRepository.TieneDatosRelacionadosAsync(id))
            {
                return ResultadoUsuario.Falla(ErrorUsuario.Conflicto, MensajeDatosRelacionados);
            }

            await _usuarioRepository.DeleteAsync(id);

            // Bitácora de eliminación: JSON del registro eliminado, sin contraseña.
            await _bitacoraService.RegistrarAsync(actor, Modulo, "Eliminar", BitacoraService.DatosUsuario(usuario));
            return ResultadoUsuario.Ok($"El usuario \"{usuario.NombreUsuario}\" se eliminó correctamente.");
        }

        // ---------- AYUDAS ----------

        /// <summary>Pasa los datos del request a la entidad, sin espacios sobrantes.</summary>
        private static Usuario Limpiar(UsuarioRequest datos) => new()
        {
            NombreUsuario = datos.NombreUsuario?.Trim() ?? string.Empty,
            NombreCompleto = datos.NombreCompleto?.Trim() ?? string.Empty,
            Correo = datos.Correo?.Trim() ?? string.Empty,
            Estado = datos.Estado?.Trim() ?? string.Empty
        };

        /// <summary>"Todos los datos son requeridos" + formatos + nombre de usuario único.</summary>
        private async Task<ResultadoUsuario?> ValidarAsync(Usuario usuario, string? contrasena, int excluirId)
        {
            if (usuario.NombreUsuario.Length == 0)
                return Validacion("El nombre de usuario es requerido.", "nombreUsuario");
            if (usuario.NombreUsuario.Length > 50)
                return Validacion("El nombre de usuario no puede superar 50 caracteres.", "nombreUsuario");

            if (usuario.NombreCompleto.Length == 0)
                return Validacion("El nombre completo es requerido.", "nombreCompleto");
            if (usuario.NombreCompleto.Length > 150)
                return Validacion("El nombre completo no puede superar 150 caracteres.", "nombreCompleto");

            if (usuario.Correo.Length == 0)
                return Validacion("El correo es requerido.", "correo");
            if (usuario.Correo.Length > 150 || !CorreoValido(usuario.Correo))
                return Validacion("El correo no tiene un formato válido.", "correo");

            if (contrasena is { Length: > 100 })
                return Validacion("La contraseña no puede superar 100 caracteres.", "contrasena");

            if (!EstadosUsuario.Todos.Contains(usuario.Estado))
                return Validacion("El estado debe ser Activo, Inactivo o Bloqueado.", "estado");

            // 409 Conflict: el recurso choca con uno que ya existe.
            if (await _usuarioRepository.ExisteNombreUsuarioAsync(usuario.NombreUsuario, excluirId))
                return ResultadoUsuario.Falla(ErrorUsuario.Conflicto, "Ya existe un usuario con ese nombre de usuario.", "nombreUsuario");

            return null;
        }

        private static bool CorreoValido(string correo)
        {
            try
            {
                return new MailAddress(correo).Address == correo;
            }
            catch (FormatException)
            {
                return false;
            }
        }

        private static ResultadoUsuario Validacion(string mensaje, string campo) =>
            ResultadoUsuario.Falla(ErrorUsuario.Validacion, mensaje, campo);

        private static ResultadoUsuario NoEncontrado() =>
            ResultadoUsuario.Falla(ErrorUsuario.NoEncontrado, "El usuario indicado no existe.");
    }
}
