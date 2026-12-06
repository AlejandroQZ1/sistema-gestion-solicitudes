using System.Data;
using System.Text.Json;
using AdministracionSoluciones.Api.Entities;
using AdministracionSoluciones.Entities;
using TipoCatalogo = AdministracionSoluciones.Entities.TipoCatalogo;
using CatalogoItem = AdministracionSoluciones.Entities.CatalogoItem;
using AdministracionSoluciones.Repository;
using AdministracionSoluciones.Services;
using AdministracionSoluciones.Services.Abstract;
using Microsoft.Extensions.Logging.Abstractions;

var tests = new (string Name, Func<Task> Run)[]
{
    ("SOL1 rejects empty consecutive", RejectsEmptyConsecutive),
    ("SOL1 forces NUEVA and returns inserted ID", CreatesAsNew),
    ("SOL1 rejects response date before entry date", RejectsResponseBeforeEntry),
    ("SOL1 rejects response document over MySQL VARCHAR limit", RejectsLongResponseDocument),
    ("SOL1 rejects start document over MySQL VARCHAR limit", RejectsLongStartDocument),
    ("SOL1 update rejects oversized document before persistence", UpdateRejectsLongDocuments),
    ("SOL1 accepts 255-character documents and records create audit", AcceptsDocumentLimitAndAuditsCreate),
    ("SOL1 JSON contract matches React field names", MapsReactContract),
    ("SOL2 rejects month outside 1-12", RejectsInvalidMonth),
    ("SOL2 rejects year outside 2000-2100", RejectsInvalidYear),
    ("SOL2 rejects billing percentage outside 0-100", RejectsInvalidPercentage),
    ("SOL2 rejects hours above original maximum", RejectsHoursAboveMaximum),
    ("SOL2 rejects decimal precision outside MySQL scale", RejectsExcessDecimalScale),
    ("SOL2 checks two-decimal scale for hours and billing percentage", RejectsHoursAndPercentageScale),
    ("SOL2 rejects amount above original maximum", RejectsAmountAboveMaximum),
    ("SOL2 rejects observations above 1000 Unicode characters", RejectsLongObservations),
    ("SOL2 accepts original and schema limits and audits creation", AcceptsBreakdownLimitsAndAudits),
    ("SOL2 scopes and audits list and detail queries", QueriesBreakdownsAndAudits),
    ("SOL2 update validates and audits the saved values", UpdatesBreakdownAndAudits),
    ("SOL2 prevents update or deletion through another request route", EnforcesRequestAssociation),
    ("SOL2 protects EXT7-derived rows from deletion", ProtectsApprovedProposalBreakdowns),
    ("SOL2 deletes and audits an ordinary breakdown", DeletesOrdinaryBreakdown),
    ("SOL2 JSON request requires original numeric fields", RequiresBreakdownInputs),
    ("SOL2 JSON contract exposes API fields and approved origin", MapsBreakdownContract)
};

var failures = 0;
foreach (var test in tests)
{
    try
    {
        await test.Run();
        Console.WriteLine($"PASS {test.Name}");
    }
    catch (Exception error)
    {
        failures++;
        Console.WriteLine($"FAIL {test.Name}: {error.Message}");
    }
}

Console.WriteLine($"Result: {tests.Length - failures}/{tests.Length} tests passed.");
return failures == 0 ? 0 : 1;

static async Task RejectsEmptyConsecutive()
{
    var (service, repository, _) = CreateRequestService();
    var result = await service.CrearAsync(new Solicitud { Titulo = "Título", FechaIngreso = DateTime.Today }, "tester");
    Assert(!result.Exito && result.Campo == nameof(Solicitud.ConsecutivoOficio), "Expected field validation error.");
    Assert(repository.CreateCalls == 0, "Invalid request must not reach persistence.");
}

static async Task CreatesAsNew()
{
    var (service, repository, audit) = CreateRequestService();
    var result = await service.CrearAsync(new Solicitud
    {
        ConsecutivoOficio = " SOL-TEST-01 ", Titulo = " Solicitud de prueba ",
        FechaIngreso = DateTime.Today, EstadoSolicitudID = 999
    }, "tester");
    Assert(result.Exito, result.Mensaje);
    Assert(repository.LastCreated?.EstadoSolicitudID == 1, "Creation must force the catalog state NUEVA.");
    Assert(repository.LastCreated?.Titulo == "Solicitud de prueba", "Text fields must be normalized.");
    Assert(result.Id == 17, "Creation response should provide the inserted ID.");
    Assert(audit.Actor == "tester" && audit.Module == "Solicitudes" && audit.Action == "Crear",
        "Creation must register the authenticated actor and action in the audit log.");
}

static async Task RejectsResponseBeforeEntry()
{
    var (service, repository, _) = CreateRequestService();
    var result = await service.CrearAsync(new Solicitud
    {
        ConsecutivoOficio = "SOL-TEST-02", Titulo = "Solicitud", FechaIngreso = DateTime.Today,
        FechaRespuesta = DateTime.Today.AddDays(-1)
    }, "tester");
    Assert(!result.Exito && result.Campo == nameof(Solicitud.FechaRespuesta), "Expected date validation error.");
    Assert(repository.CreateCalls == 0, "Invalid request must not reach persistence.");
}

static async Task RejectsInvalidMonth()
{
    var (service, factory) = CreateBreakdownService();
    var result = await service.CrearAsync(new Desglose { SolicitudID = 1, Mes = 13, Anio = 2026, Horas = 1, Monto = 1, PorcentajeCobro = 100 }, "tester");
    Assert(!result.Exito && result.Campo == nameof(Desglose.Mes), "Expected month validation error.");
    Assert(factory.Calls == 0, "Invalid data must not open a database connection.");
}

static async Task RejectsInvalidYear()
{
    var (service, factory) = CreateBreakdownService();
    var result = await service.CrearAsync(new Desglose { SolicitudID = 1, Mes = 1, Anio = 2101, Horas = 1, Monto = 1, PorcentajeCobro = 100 }, "tester");
    Assert(!result.Exito && result.Campo == nameof(Desglose.Anio), "Expected year validation error.");
    Assert(factory.Calls == 0, "Invalid data must not open a database connection.");
}

static async Task RejectsInvalidPercentage()
{
    var (service, factory) = CreateBreakdownService();
    var result = await service.CrearAsync(new Desglose { SolicitudID = 1, Mes = 1, Anio = 2026, Horas = 1, Monto = 1, PorcentajeCobro = 101 }, "tester");
    Assert(!result.Exito && result.Campo == nameof(Desglose.PorcentajeCobro), "Expected billing percentage validation error.");
    Assert(factory.Calls == 0, "Invalid data must not open a database connection.");
}

static async Task RejectsHoursAboveMaximum()
{
    var (service, factory) = CreateBreakdownService();
    var desglose = ValidBreakdown();
    desglose.Horas = 10000.01m;
    var result = await service.CrearAsync(desglose, "tester");
    Assert(!result.Exito && result.Campo == nameof(Desglose.Horas), "Expected hours maximum validation error.");
    Assert(factory.Calls == 0, "Invalid hours must be rejected before persistence.");
}

static async Task RejectsExcessDecimalScale()
{
    var (service, factory) = CreateBreakdownService();
    var desglose = ValidBreakdown();
    desglose.Monto = 10.001m;
    var result = await service.CrearAsync(desglose, "tester");
    Assert(!result.Exito && result.Campo == nameof(Desglose.Monto), "Expected MySQL decimal scale validation error.");
    Assert(factory.Calls == 0, "Excess decimal scale must be rejected before persistence.");
}

static async Task RejectsHoursAndPercentageScale()
{
    var (service, factory) = CreateBreakdownService();
    var hours = ValidBreakdown();
    hours.Horas = 0.001m;
    var hoursResult = await service.CrearAsync(hours, "tester");
    var percentage = ValidBreakdown();
    percentage.PorcentajeCobro = 1.001m;
    var percentageResult = await service.CrearAsync(percentage, "tester");
    Assert(!hoursResult.Exito && hoursResult.Campo == nameof(Desglose.Horas), "Expected hours scale validation error.");
    Assert(!percentageResult.Exito && percentageResult.Campo == nameof(Desglose.PorcentajeCobro), "Expected billing percentage scale validation error.");
    Assert(factory.Calls == 0, "Invalid decimal scale must be rejected before persistence.");
}

static async Task RejectsAmountAboveMaximum()
{
    var (service, factory) = CreateBreakdownService();
    var desglose = ValidBreakdown();
    desglose.Monto = 999999999999.01m;
    var result = await service.CrearAsync(desglose, "tester");
    Assert(!result.Exito && result.Campo == nameof(Desglose.Monto), "Expected original amount maximum validation error.");
    Assert(factory.Calls == 0, "Invalid amount must be rejected before persistence.");
}

static async Task RejectsLongObservations()
{
    var (service, factory) = CreateBreakdownService();
    var desglose = ValidBreakdown();
    desglose.Observaciones = string.Concat(Enumerable.Repeat("😀", 1001));
    var result = await service.CrearAsync(desglose, "tester");
    Assert(!result.Exito && result.Campo == nameof(Desglose.Observaciones), "Expected 1000-character observation limit.");
    Assert(factory.Calls == 0, "Oversized observations must be rejected before persistence.");
}

static async Task AcceptsBreakdownLimitsAndAudits()
{
    var (service, repository, audit) = CreateFakeBreakdownService();
    var desglose = ValidBreakdown();
    desglose.Horas = 10000m;
    desglose.Monto = 999999999999m;
    desglose.PorcentajeCobro = 100m;
    desglose.Observaciones = string.Concat(Enumerable.Repeat("😀", 1000));
    var result = await service.CrearAsync(desglose, "tester");
    Assert(result.Exito, result.Mensaje);
    Assert(repository.InsertCalls == 1, "A valid boundary record should be inserted.");
    var inserted = repository.Last ?? throw new InvalidOperationException("The inserted breakdown was not reloaded.");
    Assert(inserted.IVA == 129999999999.87m && inserted.Total == 1129999999998.87m,
        "Persisted IVA and total should be read from the calculated values.");
    Assert(audit.Actor == "tester" && audit.Module == "Desgloses" && audit.Action == "Crear",
        "Creation must record the actor and saved breakdown in the audit log.");
}

static async Task UpdatesBreakdownAndAudits()
{
    var (service, repository, audit) = CreateFakeBreakdownService();
    repository.Seed = ValidBreakdown();
    repository.Seed.DesgloseID = 31;
    repository.Seed.IVA = 1.30m;
    repository.Seed.Total = 11.30m;
    var updated = ValidBreakdown();
    updated.DesgloseID = 31;
    updated.Monto = 20m;
    var result = await service.ActualizarAsync(updated, "tester");
    Assert(result.Exito, result.Mensaje);
    Assert(repository.UpdateCalls == 1 && repository.Last?.Total == 22.60m,
        "Update should save and reread database-calculated amounts.");
    Assert(audit.Actor == "tester" && audit.Action == "Actualizar", "Update must be audited.");
}

static async Task QueriesBreakdownsAndAudits()
{
    var (service, repository, audit) = CreateFakeBreakdownService();
    repository.Seed = ValidBreakdown();
    repository.Seed.DesgloseID = 32;
    var list = await service.GetAllAsync(1, "tester");
    Assert(list.Count() == 1 && repository.LastListRequestId == 1,
        "Listing breakdowns for a request should preserve the request filter.");
    Assert(audit.Actor == "tester" && audit.Action == "Consultar", "The list operation should be audited.");
    var detail = await service.GetByIdAsync(32, "tester");
    Assert(detail?.DesgloseID == 32 && audit.Action == "Consultar", "Detail reads should return and audit the requested breakdown.");
}

static async Task ProtectsApprovedProposalBreakdowns()
{
    var (service, repository, audit) = CreateFakeBreakdownService();
    repository.Seed = ValidBreakdown();
    repository.Seed.DesgloseID = 44;
    repository.Seed.PropuestaID = 9;
    repository.Seed.DesglosePropuestaID = 81;
    var result = await service.EliminarAsync(44, "tester");
    Assert(!result.Exito && result.Mensaje == DesgloseService.MensajeDesgloseDerivado,
        "A breakdown linked to an EXT7 proposal must be retained.");
    Assert(repository.DeleteCalls == 0 && audit.Action != "Eliminar",
        "A derived breakdown must not reach deletion or be audited as deleted.");
}

static async Task EnforcesRequestAssociation()
{
    var (service, repository, _) = CreateFakeBreakdownService();
    repository.Seed = ValidBreakdown();
    repository.Seed.DesgloseID = 43;
    var updated = ValidBreakdown();
    updated.DesgloseID = 43;
    var updateResult = await service.ActualizarAsync(updated, "tester", solicitudEsperadaId: 2);
    var deleteResult = await service.EliminarAsync(43, "tester", solicitudEsperadaId: 2);
    Assert(!updateResult.Exito && !deleteResult.Exito, "Cross-request routes must not modify another request's breakdown.");
    Assert(repository.UpdateCalls == 0 && repository.DeleteCalls == 0,
        "Association mismatch must be rejected before repository mutation.");
}

static async Task DeletesOrdinaryBreakdown()
{
    var (service, repository, audit) = CreateFakeBreakdownService();
    repository.Seed = ValidBreakdown();
    repository.Seed.DesgloseID = 45;
    var result = await service.EliminarAsync(45, "tester");
    Assert(result.Exito && repository.DeleteCalls == 1, "An ordinary breakdown should be deleted.");
    Assert(audit.Actor == "tester" && audit.Action == "Eliminar", "Successful deletion must be audited.");
}

static Task MapsBreakdownContract()
{
    var entity = ValidBreakdown();
    entity.DesgloseID = 51;
    entity.IVA = 1.30m;
    entity.Total = 11.30m;
    entity.PropuestaID = 5;
    entity.DesglosePropuestaID = 12;
    var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
    using var json = JsonDocument.Parse(JsonSerializer.Serialize(DesgloseMapper.ToFila(entity), options));
    var root = json.RootElement;
    Assert(root.GetProperty("id").GetInt32() == 51
        && root.GetProperty("solicitudId").GetInt32() == entity.SolicitudID
        && root.GetProperty("iva").GetDecimal() == 1.30m
        && root.GetProperty("total").GetDecimal() == 11.30m
        && root.GetProperty("derivadoDePropuesta").GetBoolean(),
        "React contract must expose camel-case fields, calculated values and proposal origin.");
    return Task.CompletedTask;
}

static Task RequiresBreakdownInputs()
{
    const string requestJson = """{"mes":1,"anio":2026,"monto":10,"observaciones":null,"porcentajeCobro":100}""";
    var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
    var request = JsonSerializer.Deserialize<DesgloseRequest>(requestJson, options)
        ?? throw new InvalidOperationException("Could not deserialize the breakdown request.");
    var errors = DesgloseMapper.ValidarCamposRequeridos(request);
    Assert(errors.ContainsKey(nameof(DesgloseRequest.Horas)) && errors.Count == 1,
        "Missing required numeric fields must not silently become valid zero values.");
    return Task.CompletedTask;
}

static async Task RejectsLongResponseDocument()
{
    var (service, repository, _) = CreateRequestService();
    var solicitud = ValidRequest();
    solicitud.DocumentoRespuesta = new string('x', 256);
    var result = await service.CrearAsync(solicitud, "tester");
    Assert(!result.Exito && result.Campo == nameof(Solicitud.DocumentoRespuesta), "Expected response document length error.");
    Assert(repository.CreateCalls == 0, "Oversized document must not reach persistence.");
}

static async Task RejectsLongStartDocument()
{
    var (service, repository, _) = CreateRequestService();
    var solicitud = ValidRequest();
    solicitud.DocumentoInicio = new string('x', 256);
    var result = await service.CrearAsync(solicitud, "tester");
    Assert(!result.Exito && result.Campo == nameof(Solicitud.DocumentoInicio), "Expected start document length error.");
    Assert(repository.CreateCalls == 0, "Oversized document must not reach persistence.");
}

static async Task UpdateRejectsLongDocuments()
{
    var (service, repository, _) = CreateRequestService();
    var solicitud = ValidRequest();
    solicitud.SolicitudID = 17;
    solicitud.EstadoSolicitudID = 1;
    solicitud.DocumentoRespuesta = new string('x', 256);
    var result = await service.ActualizarAsync(solicitud, "tester");
    Assert(!result.Exito && result.Campo == nameof(Solicitud.DocumentoRespuesta), "Expected document length error during update.");
    Assert(repository.UpdateCalls == 0, "Oversized document update must not reach persistence.");
}

static async Task AcceptsDocumentLimitAndAuditsCreate()
{
    var (service, repository, audit) = CreateRequestService();
    var solicitud = ValidRequest();
    solicitud.DocumentoRespuesta = new string('r', 255);
    solicitud.DocumentoInicio = new string('i', 255);
    var result = await service.CrearAsync(solicitud, "tester");
    Assert(result.Exito, result.Mensaje);
    Assert(repository.CreateCalls == 1, "Exactly 255 characters should be accepted by validation.");
    Assert(audit.Action == "Crear" && audit.Actor == "tester", "The create action should be audited.");

    var unicodeSolicitud = ValidRequest();
    unicodeSolicitud.ConsecutivoOficio = "SOL-TEST-UNICODE";
    unicodeSolicitud.DocumentoRespuesta = string.Concat(Enumerable.Repeat("😀", 255));
    var unicodeResult = await service.CrearAsync(unicodeSolicitud, "tester");
    Assert(unicodeResult.Exito, "255 utf8mb4 characters should be counted as characters, not UTF-16 code units.");
}

static Task MapsReactContract()
{
    const string requestJson = """
        {"consecutivoOficio":"SOL1-JSON","documentoRespuesta":"respuesta.pdf","documentoInicio":"inicio.pdf","titulo":"Contrato","descripcion":"Detalle","representanteID":7,"observaciones":"Nota","estadoSolicitudID":2,"fechaIngreso":"2026-01-02","fechaRespuesta":null,"fechaInicio":null}
        """;
    var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
    var request = JsonSerializer.Deserialize<SolicitudRequest>(requestJson, options)
        ?? throw new InvalidOperationException("Could not deserialize the React request payload.");
    var entity = SolicitudMapper.ToEntity(request, 42);
    Assert(entity.SolicitudID == 42 && entity.DocumentoRespuesta == "respuesta.pdf"
        && entity.DocumentoInicio == "inicio.pdf" && entity.RepresentanteID == 7
        && entity.EstadoSolicitudID == 2, "Request JSON fields must map to the Solicitud entity.");

    var response = SolicitudMapper.ToFila(entity);
    using var document = JsonDocument.Parse(JsonSerializer.Serialize(response, options));
    var root = document.RootElement;
    Assert(root.GetProperty("id").GetInt32() == 42
        && root.GetProperty("documentoRespuesta").GetString() == "respuesta.pdf"
        && root.GetProperty("documentoInicio").GetString() == "inicio.pdf"
        && root.GetProperty("representanteID").GetInt32() == 7
        && root.GetProperty("estadoSolicitudID").GetInt32() == 2,
        "Response JSON field names must match the React form contract.");
    return Task.CompletedTask;
}

static Solicitud ValidRequest() => new()
{
    ConsecutivoOficio = "SOL-TEST-LIMIT",
    Titulo = "Solicitud de prueba",
    FechaIngreso = DateTime.Today
};

static (SolicitudService Service, FakeSolicitudRepository Repository, FakeAudit Audit) CreateRequestService()
{
    var repository = new FakeSolicitudRepository();
    repository.Existing = new Solicitud { SolicitudID = 17, EstadoSolicitudID = 1 };
    var audit = new FakeAudit();
    var service = new SolicitudService(repository, audit, new FakeMail(), new FakeCatalog(), NullLogger<SolicitudService>.Instance);
    return (service, repository, audit);
}

static (DesgloseService Service, ThrowingConnectionFactory Factory) CreateBreakdownService()
{
    var factory = new ThrowingConnectionFactory();
    return (new DesgloseService(new DesgloseRepository(factory), new FakeAudit()), factory);
}

static (DesgloseService Service, FakeDesgloseRepository Repository, FakeAudit Audit) CreateFakeBreakdownService()
{
    var repository = new FakeDesgloseRepository();
    var audit = new FakeAudit();
    return (new DesgloseService(repository, audit), repository, audit);
}

static Desglose ValidBreakdown() => new()
{
    SolicitudID = 1,
    Mes = 1,
    Anio = 2026,
    Horas = 1m,
    Monto = 10m,
    PorcentajeCobro = 100m
};

static void Assert(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}

sealed class FakeSolicitudRepository : ISolicitudRepository
{
    public Solicitud? Existing { get; set; }
    public Solicitud? LastCreated { get; private set; }
    public int CreateCalls { get; private set; }
    public int UpdateCalls { get; private set; }
    public Task<(IEnumerable<Solicitud> Items, int Total, int Pagina)> ListarAsync(int pagina) => Task.FromResult<(IEnumerable<Solicitud>, int, int)>(([], 0, pagina));
    public Task<Solicitud?> ObtenerAsync(int id) => Task.FromResult<Solicitud?>(LastCreated ?? Existing);
    public Task<int> CrearAsync(Solicitud solicitud) { CreateCalls++; solicitud.SolicitudID = 17; LastCreated = solicitud; return Task.FromResult(17); }
    public Task<bool> ActualizarAsync(Solicitud solicitud, int estadoAnteriorId) { UpdateCalls++; return Task.FromResult(true); }
    public Task<bool> ActualizarPublicacionAsync(int solicitudId, bool publicadoAnterior, DateTime? fechaAnterior, bool publicadoNuevo, DateTime? fechaNueva) => Task.FromResult(false);
    public Task<IEnumerable<Solicitud>> ListarPublicadasVigentesAsync(DateTime fechaActual) => Task.FromResult<IEnumerable<Solicitud>>([]);
    public Task<bool> ActualizarEstadoAsync(int solicitudId, int estadoAnteriorId, int estadoNuevoId) => Task.FromResult(false);
    public Task<bool> EliminarAsync(int id) => Task.FromResult(false);
    public Task<int?> ObtenerIdEstadoAsync(string identificador) => Task.FromResult<int?>(identificador == "NUEVA" ? 1 : null);
    public Task<IEnumerable<Solicitud>> ListarPendientesDeVencimientoAsync() => Task.FromResult<IEnumerable<Solicitud>>([]);
}

sealed class FakeAudit : IBitacoraService
{
    public string? Actor { get; private set; }
    public string? Module { get; private set; }
    public string? Action { get; private set; }
    public object? Data { get; private set; }

    public Task RegistrarAsync(string usuario, string modulo, string accion, object? datos = null)
    {
        Actor = usuario;
        Module = modulo;
        Action = accion;
        Data = datos;
        return Task.CompletedTask;
    }
    public Task RegistrarAsync(string usuario, string modulo, string accion, object? datos, IDbConnection connection, IDbTransaction transaction) => Task.CompletedTask;
}

sealed class FakeDesgloseRepository : IDesgloseRepository
{
    public Desglose? Seed { get; set; }
    public Desglose? Last { get; private set; }
    public int InsertCalls { get; private set; }
    public int UpdateCalls { get; private set; }
    public int DeleteCalls { get; private set; }
    public int? LastListRequestId { get; private set; }
    public Task<IEnumerable<Desglose>> GetAllAsync(int? solicitudId = null)
    {
        LastListRequestId = solicitudId;
        return Task.FromResult<IEnumerable<Desglose>>(Seed == null ? [] : [Seed]);
    }
    public Task<Desglose?> GetByIdAsync(int id) => Task.FromResult<Desglose?>(Last ?? Seed);
    public Task<int> InsertAsync(Desglose desglose)
    {
        InsertCalls++;
        desglose.DesgloseID = 71;
        desglose.IVA = decimal.Round(desglose.Monto * 0.13m, 2, MidpointRounding.AwayFromZero);
        desglose.Total = desglose.Monto + desglose.IVA;
        Last = desglose;
        return Task.FromResult(desglose.DesgloseID);
    }
    public Task<int> UpdateAsync(Desglose desglose, int? solicitudEsperadaId = null)
    {
        UpdateCalls++;
        desglose.IVA = decimal.Round(desglose.Monto * 0.13m, 2, MidpointRounding.AwayFromZero);
        desglose.Total = desglose.Monto + desglose.IVA;
        Last = desglose;
        return Task.FromResult(1);
    }
    public Task<int> DeleteAsync(int id, int? solicitudEsperadaId = null) { DeleteCalls++; return Task.FromResult(1); }
    public Task<IEnumerable<Solicitud>> GetSolicitudesParaComboAsync() => Task.FromResult<IEnumerable<Solicitud>>([]);
    public Task<Solicitud?> GetSolicitudByIdAsync(int solicitudId) =>
        Task.FromResult<Solicitud?>(solicitudId == 1 ? new Solicitud { SolicitudID = 1 } : null);
}

sealed class FakeMail : ICorreoService
{
    public Task<bool> EnviarCambioEstadoAsync(string destinatario, string consecutivoOficio, string tituloSolicitud, string estadoAnterior, string estadoNuevo, string usuarioActual) => Task.FromResult(true);
}

sealed class FakeCatalog : ICatalogoLookupService
{
    public Task<CatalogoItem?> ObtenerAsync(TipoCatalogo tipo, int id) => Task.FromResult<CatalogoItem?>(new CatalogoItem { Id = id, Identificador = "NUEVA" });
}

sealed class ThrowingConnectionFactory : IDbConnectionFactory
{
    public int Calls { get; private set; }
    public IDbConnection CreateConnection() { Calls++; throw new InvalidOperationException("Unexpected database access in validation test."); }
}
