using AdministracionSoluciones.Entities;

namespace AdministracionSoluciones.Repository;

public interface IDesgloseRepository
{
    Task<IEnumerable<Desglose>> GetAllAsync(int? solicitudId = null);
    Task<Desglose?> GetByIdAsync(int id);
    Task<int> InsertAsync(Desglose desglose);
    Task<int> UpdateAsync(Desglose desglose, int? solicitudEsperadaId = null);
    Task<int> DeleteAsync(int id, int? solicitudEsperadaId = null);
    Task<IEnumerable<Solicitud>> GetSolicitudesParaComboAsync();
    Task<Solicitud?> GetSolicitudByIdAsync(int solicitudId);
}
