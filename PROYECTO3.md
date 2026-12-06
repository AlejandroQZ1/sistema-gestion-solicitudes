# Proyecto 3 - Base general

Arquitectura del tercer avance:

```text
AdministracionSoluciones.React
          | HTTP + JSON + JWT
          v
AdministracionSoluciones.Api
          |
          v
Services -> Repository/Dapper -> MySQL
```

## Proyectos

- `AdministracionSoluciones.Api`: API REST en .NET 8. En su raíz están
  `Program.cs`, `SesionEndpoint.cs` y `TareaEndpoint.cs`. La carpeta `Entities`
  contiene los modelos, `Services` las interfaces y reglas de negocio y
  `Repository` el acceso a MySQL con Dapper.
- `AdministracionSoluciones.React`: interfaz independiente en React y Vite.
  En `src`, las pantallas están en `pages`, los componentes en `components`
  y las llamadas HTTP en `services`.

El filtro `Proyecto3.slnf` abre la API del tercer avance en Visual Studio.
La solución completa también contiene los proyectos de avances anteriores.

## Decisiones confirmadas

- React es obligatorio para la interfaz.
- La interfaz se comunica exclusivamente con la API mediante `fetch`.
- La API es la única aplicación con acceso a Services, Repository y MySQL.
- SOL5 y SOL6 están excluidas por ser procesos automáticos.
- SOL7, TAR2 y TAR3 están fuera del alcance de este avance.
- Las cinco historias excluidas no tendrán menús, rutas, endpoints ni pruebas.

## Primera ejecución

Para una base MySQL local nueva y vacía, crear el esquema con
`BaseDatos/siges_completa.sql`. Luego seleccionar la base `siges` y ejecutar,
en este orden, `BaseDatos/04_Modulo_Externo.sql` y
`BaseDatos/05_Ext7_Aprobacion.sql`. El primero agrega las columnas de
publicación que lee el repositorio de solicitudes y el segundo incorpora
la procedencia de los desgloses. Esta secuencia se probó en una base local vacía.

API:

```powershell
Copy-Item AdministracionSoluciones.Api/appsettings.example.json `
  AdministracionSoluciones.Api/appsettings.Development.json
dotnet run --project AdministracionSoluciones.Api --launch-profile https
```

Interfaz:

```powershell
Set-Location AdministracionSoluciones.React
Copy-Item .env.example .env.local
npm install
npm run dev
```

Direcciones locales:

- React: `http://localhost:5173`
- Swagger: `https://localhost:7261/swagger`
- Inicio de sesión: `POST /api/v1/sesion`. Usa un usuario de MySQL y la misma clave de cifrado con que se guardó su contraseña.

## TAR1 - Tareas de las solicitudes

El menú Solicitudes abre el listado paginado. La acción Tareas de cada fila
lleva al mantenimiento de esa solicitud.

- endpoints REST protegidos con JWT para listar, consultar, crear, editar y eliminar;
- paginación en MySQL con un máximo de 5 solicitudes o 10 tareas por página;
- respuestas `200`, `201` con `Location`, `204`, `400`, `401`, `404`, `409` y `500` según corresponda;
- bitácora de consultas y operaciones reutilizando `TareaService` y `TareaRepository`;
- listado por solicitud, formulario y confirmación de eliminación en React;
- usuario de la sesión seleccionado por defecto al crear una tarea.

El listado de solicitudes incluye la acción Tareas de TAR1. El mantenimiento
completo de solicitudes corresponde a SOL1.

Rutas principales:

```text
POST   /api/v1/sesion
GET    /api/v1/solicitudes?pagina=1&cantidad=5
GET    /api/v1/solicitudes/{solicitudId}/tareas?pagina=1&cantidad=10
GET    /api/v1/solicitudes/{solicitudId}/tareas/opciones
GET    /api/v1/solicitudes/{solicitudId}/tareas/{id}
POST   /api/v1/solicitudes/{solicitudId}/tareas
PUT    /api/v1/solicitudes/{solicitudId}/tareas/{id}
DELETE /api/v1/solicitudes/{solicitudId}/tareas/{id}
```
