# SIGES API

API REST del Proyecto 3. `Program.cs` registra las dependencias y las rutas de
`SesionEndpoint.cs` y `TareaEndpoint.cs`. Las carpetas `Entities`, `Services`
y `Repository` contienen los modelos, la lógica de negocio y el acceso a
MySQL con Dapper. La interfaz React consume la API mediante HTTP.

## Configuración local

1. Copie `appsettings.example.json` como `appsettings.Development.json`.
2. Configure la conexión y la misma clave de cifrado Base64 que se usó para las contraseñas de esa base.
3. Ejecute `dotnet run --project AdministracionSoluciones.Api --launch-profile https`.
4. Abra `https://localhost:7261/swagger`.

En desarrollo, si no se configura `Jwt:Key`, la API genera una clave al iniciar.
Para despliegue, configure `Jwt__Key` con una clave secreta de al menos 32 bytes.

La API permite por defecto el origen `http://localhost:5173`. Para otros
ambientes, configure `Cors:AllowedOrigins` sin usar `AllowAnyOrigin`.

## Alcance de esta base

- Swagger/OpenAPI.
- CORS restringido para React.
- Inicio de sesión en `POST /api/v1/sesion` y autenticación JWT.
- manejo global de errores con respuestas `ProblemDetails`.
- registro de las dependencias activas de Services y Repository.
- mantenimiento de tareas en el contexto de cada solicitud.

No se agregan endpoints para SOL5, SOL6, SOL7, TAR2 ni TAR3.
