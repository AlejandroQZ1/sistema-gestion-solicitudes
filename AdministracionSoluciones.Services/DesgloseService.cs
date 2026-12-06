using MySqlConnector;
using System.Text;
using AdministracionSoluciones.Entities;
using AdministracionSoluciones.Repository;
using AdministracionSoluciones.Services.Abstract;

namespace AdministracionSoluciones.Services
{
    /// <summary>
    /// SOL2 - Reglas de negocio para la administración de desgloses de solicitudes.
    /// Valida los datos y registra las operaciones en bitácora.
    /// </summary>
    public class DesgloseService : IDesgloseService
    {
        private const string Modulo = "Desgloses";
        public const string MensajeDatosRelacionados = "No se puede eliminar un registro con datos relacionados.";
        public const string MensajeDesgloseDerivado = "No se puede eliminar un desglose proveniente de una propuesta aprobada.";

        private readonly IDesgloseRepository _desgloseRepository;
        private readonly IBitacoraService _bitacoraService;

        public DesgloseService(IDesgloseRepository desgloseRepository, IBitacoraService bitacoraService)
        {
            _desgloseRepository = desgloseRepository;
            _bitacoraService = bitacoraService;
        }

        public async Task<IEnumerable<Desglose>> GetAllAsync(int? solicitudId = null, string? usuarioActual = null)
        {
            try
            {
                var desgloses = await _desgloseRepository.GetAllAsync(solicitudId);

                if (!string.IsNullOrWhiteSpace(usuarioActual))
                {
                    var detalleConsulta = solicitudId.HasValue
                        ? $"El usuario consulta desgloses de la solicitud con ID {solicitudId}."
                        : "El usuario consulta listado general de desgloses.";
                    await _bitacoraService.RegistrarAsync(usuarioActual, Modulo, "Consultar", detalleConsulta);
                }

                return desgloses;
            }
            catch (Exception ex)
            {
                if (!string.IsNullOrWhiteSpace(usuarioActual))
                {
                    await _bitacoraService.RegistrarAsync(usuarioActual, Modulo, "Error Técnico", new { Error = ex.Message });
                }
                throw;
            }
        }

        public async Task<Desglose?> GetByIdAsync(int id, string? usuarioActual = null)
        {
            try
            {
                var desglose = await _desgloseRepository.GetByIdAsync(id);
                if (desglose != null && !string.IsNullOrWhiteSpace(usuarioActual))
                {
                    await _bitacoraService.RegistrarAsync(usuarioActual, Modulo, "Consultar", $"El usuario consulta desglose ID {id}.");
                }
                return desglose;
            }
            catch (Exception ex)
            {
                if (!string.IsNullOrWhiteSpace(usuarioActual))
                {
                    await _bitacoraService.RegistrarAsync(usuarioActual, Modulo, "Error Técnico", new { Error = ex.Message });
                }
                throw;
            }
        }

        public async Task<Resultado> CrearAsync(Desglose desglose, string usuarioActual)
        {
            try
            {
                var error = Validar(desglose);
                if (error != null)
                {
                    return error;
                }

                if (await _desgloseRepository.GetSolicitudByIdAsync(desglose.SolicitudID) == null)
                {
                    return Resultado.Error("La solicitud indicada no existe.", nameof(Desglose.SolicitudID));
                }

                desglose.DesgloseID = await _desgloseRepository.InsertAsync(desglose);

                // La bitácora utiliza los importes calculados por la base.
                var guardado = await _desgloseRepository.GetByIdAsync(desglose.DesgloseID)
                    ?? throw new InvalidOperationException("No se pudo consultar el desglose guardado.");

                await _bitacoraService.RegistrarAsync(usuarioActual, Modulo, "Crear", DatosDesglose(guardado));
                return Resultado.Ok("El desglose se registró correctamente.", desglose.DesgloseID);
            }
            catch (Exception ex)
            {
                await _bitacoraService.RegistrarAsync(usuarioActual, Modulo, "Error Técnico", new { Accion = "Crear", Error = ex.Message });
                return Resultado.Error($"Error al registrar el desglose: {ex.Message}");
            }
        }

        public async Task<Resultado> ActualizarAsync(Desglose datos, string usuarioActual, int? solicitudEsperadaId = null)
        {
            try
            {
                var anterior = await _desgloseRepository.GetByIdAsync(datos.DesgloseID);
                if (anterior == null)
                {
                    return Resultado.Error("El desglose no existe.");
                }
                if (solicitudEsperadaId.HasValue && anterior.SolicitudID != solicitudEsperadaId.Value)
                {
                    return Resultado.Error("El desglose indicado no existe para esta solicitud.");
                }

                var error = Validar(datos);
                if (error != null)
                {
                    return error;
                }

                if (await _desgloseRepository.GetSolicitudByIdAsync(datos.SolicitudID) == null)
                {
                    return Resultado.Error("La solicitud indicada no existe.", nameof(Desglose.SolicitudID));
                }

                await _desgloseRepository.UpdateAsync(datos, solicitudEsperadaId);

                var guardado = await _desgloseRepository.GetByIdAsync(datos.DesgloseID);
                if (guardado == null)
                {
                    return Resultado.Error("El desglose no existe.");
                }
                if (solicitudEsperadaId.HasValue && guardado.SolicitudID != solicitudEsperadaId.Value)
                {
                    return Resultado.Error("El desglose indicado no existe para esta solicitud.");
                }

                await _bitacoraService.RegistrarAsync(usuarioActual, Modulo, "Actualizar", new
                {
                    Anterior = DatosDesglose(anterior),
                    Actual = DatosDesglose(guardado)
                });

                return Resultado.Ok("El desglose se actualizó correctamente.");
            }
            catch (Exception ex)
            {
                await _bitacoraService.RegistrarAsync(usuarioActual, Modulo, "Error Técnico", new { Accion = "Actualizar", Error = ex.Message });
                return Resultado.Error($"Error al actualizar el desglose: {ex.Message}");
            }
        }

        public async Task<Resultado> EliminarAsync(int id, string usuarioActual, int? solicitudEsperadaId = null)
        {
            try
            {
                var desglose = await _desgloseRepository.GetByIdAsync(id);
                if (desglose == null)
                {
                    return Resultado.Error("El desglose no existe.");
                }
                if (solicitudEsperadaId.HasValue && desglose.SolicitudID != solicitudEsperadaId.Value)
                {
                    return Resultado.Error("El desglose indicado no existe para esta solicitud.");
                }

                // EXT7 writes both lineage IDs only when an approved proposal's
                // lines become the formal breakdown. Do not orphan that history.
                if (desglose.DerivadoDePropuesta)
                {
                    return Resultado.Error(MensajeDesgloseDerivado);
                }

                // Las claves foráneas impiden borrar registros con datos relacionados.
                try
                {
                    var filasEliminadas = await _desgloseRepository.DeleteAsync(id, solicitudEsperadaId);
                    if (filasEliminadas == 0)
                    {
                        return Resultado.Error("El desglose no existe.");
                    }
                }
                catch (MySqlException ex) when (ex.Number == 1451)
                {
                    return Resultado.Error(MensajeDatosRelacionados);
                }

                await _bitacoraService.RegistrarAsync(usuarioActual, Modulo, "Eliminar", DatosDesglose(desglose));
                return Resultado.Ok("El desglose se eliminó correctamente.");
            }
            catch (Exception ex)
            {
                await _bitacoraService.RegistrarAsync(usuarioActual, Modulo, "Error Técnico", new { Accion = "Eliminar", Error = ex.Message });
                return Resultado.Error($"Error al eliminar el desglose: {ex.Message}");
            }
        }

        public Task<IEnumerable<Solicitud>> GetSolicitudesParaComboAsync()
        {
            return _desgloseRepository.GetSolicitudesParaComboAsync();
        }

        public Task<Solicitud?> GetSolicitudByIdAsync(int solicitudId)
        {
            return _desgloseRepository.GetSolicitudByIdAsync(solicitudId);
        }

        // ---------- REGLAS Y CÁLCULOS ----------

        private static Resultado? Validar(Desglose d)
        {
            if (d.SolicitudID <= 0)
            {
                return Resultado.Error("Debe seleccionar una solicitud válida.", nameof(Desglose.SolicitudID));
            }
            if (d.Mes < 1 || d.Mes > 12)
            {
                return Resultado.Error("El mes debe estar comprendido entre 1 y 12.", nameof(Desglose.Mes));
            }
            if (d.Anio < 2000 || d.Anio > 2100)
            {
                return Resultado.Error("El año indicado no es válido.", nameof(Desglose.Anio));
            }
            if (d.Horas < 0)
            {
                return Resultado.Error("Las horas no pueden ser negativas.", nameof(Desglose.Horas));
            }
            if (d.Horas > 10000)
            {
                return Resultado.Error("Las horas no pueden exceder 10000.", nameof(Desglose.Horas));
            }
            if (decimal.Round(d.Horas, 2) != d.Horas)
            {
                return Resultado.Error("Las horas admiten como máximo dos decimales.", nameof(Desglose.Horas));
            }
            if (d.Monto < 0)
            {
                return Resultado.Error("El monto no puede ser negativo.", nameof(Desglose.Monto));
            }
            if (d.Monto > 999999999999m)
            {
                return Resultado.Error("El monto no puede exceder 999999999999.", nameof(Desglose.Monto));
            }
            if (decimal.Round(d.Monto, 2) != d.Monto)
            {
                return Resultado.Error("El monto admite como máximo dos decimales.", nameof(Desglose.Monto));
            }
            if (d.PorcentajeCobro < 0 || d.PorcentajeCobro > 100)
            {
                return Resultado.Error("El porcentaje de cobro debe encontrarse entre 0% y 100%.", nameof(Desglose.PorcentajeCobro));
            }
            if (decimal.Round(d.PorcentajeCobro, 2) != d.PorcentajeCobro)
            {
                return Resultado.Error("El porcentaje de cobro admite como máximo dos decimales.", nameof(Desglose.PorcentajeCobro));
            }
            if (d.Observaciones?.EnumerateRunes().Count() > 1000)
            {
                return Resultado.Error("Las observaciones no pueden exceder 1000 caracteres.", nameof(Desglose.Observaciones));
            }
            return null;
        }

        private static object DatosDesglose(Desglose d) => new
        {
            d.DesgloseID,
            d.SolicitudID,
            d.Mes,
            d.Anio,
            d.Horas,
            d.Monto,
            d.IVA,
            d.Total,
            d.Observaciones,
            d.PorcentajeCobro
        };
    }
}
