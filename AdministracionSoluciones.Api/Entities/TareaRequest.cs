namespace AdministracionSoluciones.Api.Entities;

public sealed record TareaRequest(
    string? Descripcion,
    DateTime? Fecha,
    int? UsuarioId,
    decimal? Horas);
