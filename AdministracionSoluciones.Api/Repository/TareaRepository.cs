using Dapper;
using AdministracionSoluciones.Api.Entities;
using System.Data;
using System.Text.Json;

namespace AdministracionSoluciones.Api.Repository;

// Consultas de tareas y operaciones atomicas con su registro de auditoria.
public class TareaRepository
{
    private readonly IDbConnectionFactory conexiones;

    // La factoria proporciona las conexiones MySQL configuradas para siges.
    public TareaRepository(IDbConnectionFactory conexiones)
    {
        this.conexiones = conexiones;
    }

    // Los alias relacionan los nombres SQL con las propiedades del modelo TareaFila.
    private const string Columnas = """
        SELECT t.TareaID AS Id, t.SolicitudID AS SolicitudId,
               t.DescripcionTarea AS Descripcion, t.Fecha AS Fecha,
               t.UsuarioID AS UsuarioId, t.HorasInvertidas AS Horas,
               u.NombreUsuario AS NombreUsuario, u.NombreCompleto AS NombreCompleto,
               s.ConsecutivoOficio AS Consecutivo, s.Titulo AS Titulo
        FROM tareas t
        JOIN usuarios u ON u.UsuarioID = t.UsuarioID
        JOIN solicitudes s ON s.SolicitudID = t.SolicitudID
        """;

    // Obtiene los usuarios disponibles para asignar tareas, sin consultar contraseñas.
    public async Task<IReadOnlyList<UsuarioOpcion>> UsuariosAsync()
    {
        using var conexion = conexiones.CreateConnection();
        return (await conexion.QueryAsync<UsuarioOpcion>("""
            SELECT UsuarioID AS Id, NombreUsuario AS NombreUsuario, NombreCompleto AS NombreCompleto
            FROM usuarios ORDER BY NombreCompleto, UsuarioID
            """)).AsList();
    }

    public async Task<(IReadOnlyList<SolicitudOpcion> Filas, long Cantidad)> ListarSolicitudesAsync(
        int pagina, int cantidadPorPagina)
    {
        using var conexion = conexiones.CreateConnection();
        var cantidad = await conexion.ExecuteScalarAsync<long>("SELECT COUNT(*) FROM solicitudes");
        var filas = await conexion.QueryAsync<SolicitudOpcion>("""
            SELECT SolicitudID AS Id, ConsecutivoOficio AS Consecutivo, Titulo
            FROM solicitudes ORDER BY SolicitudID DESC LIMIT @Cantidad OFFSET @Desde
            """, new { Cantidad = cantidadPorPagina, Desde = ((long)pagina - 1) * cantidadPorPagina });
        return (filas.AsList(), cantidad);
    }

    // Busca una solicitud por su identificador.
    public async Task<SolicitudOpcion?> SolicitudAsync(int id)
    {
        using var conexion = conexiones.CreateConnection();
        return await conexion.QuerySingleOrDefaultAsync<SolicitudOpcion>("""
            SELECT SolicitudID AS Id, ConsecutivoOficio AS Consecutivo, Titulo AS Titulo
            FROM solicitudes WHERE SolicitudID = @Id
            """, new { Id = id });
    }

    public async Task<(IReadOnlyList<TareaFila> Filas, long Cantidad)> ListarAsync(int solicitudId, int pagina, int cantidadPorPagina)
    {
        using var conexion = conexiones.CreateConnection();
        var cantidad = await conexion.ExecuteScalarAsync<long>("SELECT COUNT(*) FROM tareas WHERE SolicitudID = @SolicitudId", new { SolicitudId = solicitudId });
        // El registro recién creado aparece en la primera página, aunque tenga una Fecha anterior.
        var filas = await conexion.QueryAsync<TareaFila>(Columnas + " WHERE t.SolicitudID = @SolicitudId ORDER BY t.TareaID DESC LIMIT @Cantidad OFFSET @Desde",
            new { SolicitudId = solicitudId, Cantidad = cantidadPorPagina, Desde = ((long)pagina - 1) * cantidadPorPagina });
        return (filas.AsList(), cantidad);
    }

    // Busca la tarea por su identificador y verifica a qué solicitud pertenece.
    public async Task<TareaFila?> ObtenerAsync(int id, int solicitudId)
    {
        using var conexion = conexiones.CreateConnection();
        return await conexion.QuerySingleOrDefaultAsync<TareaFila>(Columnas + " WHERE t.TareaID = @Id AND t.SolicitudID = @SolicitudId", new { Id = id, SolicitudId = solicitudId });
    }

    // Inserta la tarea y su bitácora en una misma transacción.
    public async Task<TareaFila> CrearAsync(int solicitudId, TareaDatos modelo, string actor)
    {
        using var conexion = conexiones.CreateConnection();
        conexion.Open();
        using var transaccion = conexion.BeginTransaction();
        var id = await conexion.ExecuteScalarAsync<int>("""
            INSERT INTO tareas(SolicitudID, DescripcionTarea, Fecha, UsuarioID, HorasInvertidas)
            VALUES (@SolicitudId, @Descripcion, @Fecha, @UsuarioId, @Horas);
            SELECT LAST_INSERT_ID();
            """, new { SolicitudId = solicitudId, modelo.Descripcion, modelo.Fecha, modelo.UsuarioId, modelo.Horas }, transaccion);
        var creada = await conexion.QuerySingleAsync<TareaFila>(
            Columnas + " WHERE t.TareaID = @Id", new { Id = id }, transaccion);
        await GuardarBitacoraAsync(conexion, transaccion, actor, "Crear tarea", creada.DatosBitacora());
        transaccion.Commit();
        return creada;
    }

    // Actualiza la tarea y registra los datos anteriores y actuales.
    public async Task<bool> EditarAsync(int id, int solicitudId, TareaDatos modelo, string actor)
    {
        using var conexion = conexiones.CreateConnection();
        conexion.Open();
        using var transaccion = conexion.BeginTransaction();
        var anterior = await BloquearAsync(conexion, transaccion, id, solicitudId);
        if (anterior is null)
        {
            return false;
        }
        await conexion.ExecuteAsync("""
            UPDATE tareas SET DescripcionTarea=@Descripcion, Fecha=@Fecha, UsuarioID=@UsuarioId, HorasInvertidas=@Horas
            WHERE TareaID=@Id AND SolicitudID=@SolicitudId
            """, new { Id = id, SolicitudId = solicitudId, modelo.Descripcion, modelo.Fecha, modelo.UsuarioId, modelo.Horas }, transaccion);
        await GuardarBitacoraAsync(conexion, transaccion, actor, "Actualizar tarea", new
        {
            Anterior = anterior.DatosBitacora(),
            Actual = new { Id = id, SolicitudId = solicitudId, modelo.Descripcion, modelo.Fecha, modelo.UsuarioId, modelo.Horas }
        });
        transaccion.Commit();
        return true;
    }

    // Elimina la tarea y conserva sus datos en la bitácora.
    public async Task<bool> EliminarAsync(int id, int solicitudId, string actor)
    {
        using var conexion = conexiones.CreateConnection();
        conexion.Open();
        using var transaccion = conexion.BeginTransaction();
        var anterior = await BloquearAsync(conexion, transaccion, id, solicitudId);
        if (anterior is null)
        {
            return false;
        }
        // La FK de cualquier registro dependiente impide el borrado (error 1451).
        await conexion.ExecuteAsync("DELETE FROM tareas WHERE TareaID=@Id AND SolicitudID=@SolicitudId", new { Id = id, SolicitudId = solicitudId }, transaccion);
        await GuardarBitacoraAsync(conexion, transaccion, actor, "Eliminar tarea", anterior.DatosBitacora());
        transaccion.Commit();
        return true;
    }

    // Bloquea la fila durante la transacción para que la bitácora conserve su estado previo real.
    private static Task<TareaFila?> BloquearAsync(IDbConnection conexion, IDbTransaction transaccion, int id, int solicitudId)
    {
        return conexion.QuerySingleOrDefaultAsync<TareaFila>("""
            SELECT TareaID AS Id, SolicitudID AS SolicitudId, DescripcionTarea AS Descripcion,
                   Fecha AS Fecha, UsuarioID AS UsuarioId, HorasInvertidas AS Horas
            FROM tareas WHERE TareaID=@Id AND SolicitudID=@SolicitudId FOR UPDATE
            """, new { Id = id, SolicitudId = solicitudId }, transaccion);
    }

    // La bitacora participa en la misma transaccion que la tarea.
    private static Task GuardarBitacoraAsync(IDbConnection conexion, IDbTransaction transaccion,
        string actor, string accion, object datos)
    {
        return conexion.ExecuteAsync(
            "INSERT INTO bitacora (Fecha, Usuario, Modulo, Accion, Detalle) VALUES (@Fecha, @Usuario, 'Tareas', @Accion, @Detalle)",
            new { Fecha = DateTime.Now, Usuario = actor, Accion = accion, Detalle = JsonSerializer.Serialize(datos) }, transaccion);
    }
}
