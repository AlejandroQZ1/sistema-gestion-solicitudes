using AdministracionSoluciones.Entities;

namespace AdministracionSoluciones.Api.Entities;

public sealed record SolicitudRequest(
    string ConsecutivoOficio,
    string? DocumentoRespuesta,
    string? DocumentoInicio,
    string Titulo,
    string? Descripcion,
    int? RepresentanteID,
    string? Observaciones,
    int EstadoSolicitudID,
    DateTime FechaIngreso,
    DateTime? FechaRespuesta,
    DateTime? FechaInicio);

public sealed record SolicitudFila(
    int Id,
    string ConsecutivoOficio,
    string? DocumentoRespuesta,
    string? DocumentoInicio,
    string Titulo,
    string? Descripcion,
    int? RepresentanteID,
    string? NombreRepresentante,
    string? Observaciones,
    int EstadoSolicitudID,
    string? NombreEstado,
    string? IdentificadorEstado,
    DateTime FechaIngreso,
    DateTime? FechaRespuesta,
    DateTime? FechaInicio,
    bool VenceHoy);

public sealed record SolicitudOpciones(
    IReadOnlyList<CatalogoOpcion> Representantes,
    IReadOnlyList<CatalogoOpcion> Estados);

public sealed record CatalogoOpcion(int Id, string Nombre, string? Identificador = null);

public sealed record SolicitudPagina(
    IReadOnlyList<SolicitudFila> Datos,
    int Pagina,
    int CantidadPorPagina,
    int TotalRegistros,
    int TotalPaginas);

public static class SolicitudMapper
{
    public static SolicitudFila ToFila(Solicitud solicitud) => new(
        solicitud.SolicitudID,
        solicitud.ConsecutivoOficio,
        solicitud.DocumentoRespuesta,
        solicitud.DocumentoInicio,
        solicitud.Titulo,
        solicitud.Descripcion,
        solicitud.RepresentanteID,
        solicitud.NombreRepresentante,
        solicitud.Observaciones,
        solicitud.EstadoSolicitudID,
        solicitud.NombreEstado,
        solicitud.IdentificadorEstado,
        solicitud.FechaIngreso,
        solicitud.FechaRespuesta,
        solicitud.FechaInicio,
        solicitud.VenceHoy);

    public static Solicitud ToEntity(SolicitudRequest request, int id = 0) => new()
    {
        SolicitudID = id,
        ConsecutivoOficio = request.ConsecutivoOficio,
        DocumentoRespuesta = request.DocumentoRespuesta,
        DocumentoInicio = request.DocumentoInicio,
        Titulo = request.Titulo,
        Descripcion = request.Descripcion,
        RepresentanteID = request.RepresentanteID,
        Observaciones = request.Observaciones,
        EstadoSolicitudID = request.EstadoSolicitudID,
        FechaIngreso = request.FechaIngreso,
        FechaRespuesta = request.FechaRespuesta,
        FechaInicio = request.FechaInicio
    };
}

public sealed record DesgloseRequest(
    int? Mes,
    int? Anio,
    decimal? Horas,
    decimal? Monto,
    string? Observaciones,
    decimal? PorcentajeCobro);

public sealed record DesgloseFila(
    int Id,
    int SolicitudId,
    int Mes,
    int Anio,
    decimal Horas,
    decimal Monto,
    decimal IVA,
    decimal Total,
    string? Observaciones,
    decimal PorcentajeCobro,
    string? ConsecutivoOficio,
    string? TituloSolicitud,
    bool DerivadoDePropuesta);

public static class DesgloseMapper
{
    public static Dictionary<string, string[]> ValidarCamposRequeridos(DesgloseRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        if (!request.Mes.HasValue) errors[nameof(request.Mes)] = ["El mes es requerido."];
        if (!request.Anio.HasValue) errors[nameof(request.Anio)] = ["El año es requerido."];
        if (!request.Horas.HasValue) errors[nameof(request.Horas)] = ["Las horas son requeridas."];
        if (!request.Monto.HasValue) errors[nameof(request.Monto)] = ["El monto es requerido."];
        if (!request.PorcentajeCobro.HasValue) errors[nameof(request.PorcentajeCobro)] = ["El porcentaje de cobro es requerido."];
        return errors;
    }

    public static DesgloseFila ToFila(Desglose d) => new(
        d.DesgloseID, d.SolicitudID, d.Mes, d.Anio, d.Horas, d.Monto,
        d.IVA, d.Total, d.Observaciones, d.PorcentajeCobro,
        d.ConsecutivoOficio, d.TituloSolicitud, d.DerivadoDePropuesta);

    public static Desglose ToEntity(DesgloseRequest request, int solicitudId, int id = 0) => new()
    {
        DesgloseID = id,
        SolicitudID = solicitudId,
        Mes = request.Mes.GetValueOrDefault(),
        Anio = request.Anio.GetValueOrDefault(),
        Horas = request.Horas.GetValueOrDefault(),
        Monto = request.Monto.GetValueOrDefault(),
        Observaciones = request.Observaciones,
        PorcentajeCobro = request.PorcentajeCobro.GetValueOrDefault()
    };
}
