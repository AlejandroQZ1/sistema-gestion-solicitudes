# Entrega SOL1 y SOL2

Paquete de transferencia del código existente de las historias SOL1 (mantenimiento de solicitudes) y SOL2 (administración de desgloses) para integración en el proyecto principal. Las rutas de código mantienen su estructura relativa al repositorio original.

## Contenido

- SOL1: listado paginado de administración, formulario de creación/edición, eliminación con tratamiento de relaciones, validaciones de negocio y endpoints autenticados.
- SOL2: listado y formularios de desgloses, operaciones CRUD bajo la solicitud correspondiente, validación del servidor, cálculo de IVA (13%) y total a cargo de las columnas generadas por MySQL, y registro mediante la bitácora existente.
- EXT7: se conserva la procedencia de los desgloses copiados de propuestas aprobadas. El servicio bloquea su eliminación ordinaria y el repositorio lee los identificadores de procedencia.
- Pruebas automatizadas de servicio y contratos en `PruebasSOL1SOL2`.
- `BaseDatos/06_Ext7_Migracion_SIGES_LOCAL.sql`, como dependencia de esquema de la trazabilidad EXT7.

## Endpoints incluidos

Todas las rutas administrativas requieren la autenticación JWT ya configurada en la API.

```text
GET    /api/v1/solicitudes/administracion?pagina=1
GET    /api/v1/solicitudes/administracion/opciones
GET    /api/v1/solicitudes/administracion/{id}
POST   /api/v1/solicitudes/administracion
PUT    /api/v1/solicitudes/administracion/{id}
DELETE /api/v1/solicitudes/administracion/{id}

GET    /api/v1/solicitudes/{solicitudId}/desgloses
GET    /api/v1/solicitudes/{solicitudId}/desgloses/{id}
POST   /api/v1/solicitudes/{solicitudId}/desgloses
PUT    /api/v1/solicitudes/{solicitudId}/desgloses/{id}
DELETE /api/v1/solicitudes/{solicitudId}/desgloses/{id}
```

SOL1 usa el tamaño de página de cinco registros del servicio existente y crea las solicitudes en estado `NUEVA`. El formulario conserva los campos definidos en la historia: consecutivo, documentos de respuesta e inicio, título, descripción, representante, observaciones, estado y fechas.

SOL2 recibe mes, año, horas, monto, observaciones y porcentaje de cobro. El IVA y el total no se escriben desde React ni desde el servicio; MySQL los calcula. La API limita las operaciones al `solicitudId` de la ruta y devuelve errores de validación, ausencia o conflicto según el caso.

## Estructura

- `AdministracionSoluciones.Api/`: endpoints, contratos y registro del host API.
- `AdministracionSoluciones.Entities/`: propiedades de desglose y resultado de operación.
- `AdministracionSoluciones.Repository/`: interfaz e implementación Dapper para desgloses.
- `AdministracionSoluciones.Services/`: validaciones, reglas, relación con solicitud y bitácora.
- `AdministracionSoluciones/`: registro compatible con el host Razor existente.
- `AdministracionSoluciones.React/`: rutas, pantallas SOL, servicio `solicitudService.js` y componentes compartidos requeridos.
- `PruebasSOL1SOL2/`: pruebas automatizadas basadas en dobles/fakes; no sustituyen una prueba de integración con MySQL.
- `BaseDatos/`: migración de trazabilidad EXT7.

## Dependencias de integración

El proyecto principal debe conservar la estructura React + Vite, API ASP.NET Core 8, capas Entities/Repository/Services, Dapper, autenticación JWT y bitácora existentes. También deben estar disponibles las entidades y servicios base ya presentes en el repositorio (por ejemplo `Solicitud`, `CatalogoItem`, repositorios de solicitudes/catálogos y servicios de bitácora/correo), además de `apiClient.js`, `sessionStorage.js`, `react-router-dom`, `lucide-react` y Bootstrap del frontend existente. Esos dos servicios compartidos no se copian: `apiClient.js` contiene un fallback de URL localhost que debe configurarse en el proyecto integrador, y `sessionStorage.js` pertenece al manejo de sesión compartido.

La API requiere configuración externa en el entorno integrador, sin copiar credenciales a este paquete:

- `ConnectionStrings:DefaultConnection` para la base MySQL de integración.
- `Cifrado:Clave` para la clave AES configurada por el equipo.
- `Jwt:Key` y los valores de emisor/audiencia según el host JWT existente.
- `VITE_API_BASE_URL` para que React apunte a la API del entorno.

No se incluyen `appsettings.json`, `appsettings.Development.json`, archivos `.env`, User Secrets ni claves. El responsable debe configurar esos valores fuera del código y adaptar CORS/orígenes del host según el entorno. `VITE_API_BASE_URL` debe reemplazar el fallback local del cliente HTTP existente.

## Dependencia de esquema EXT7

`DesgloseRepository` consulta `desgloses.PropuestaID` y `desgloses.DesglosePropuestaID`. La protección de eliminación de SOL2 depende de estos campos para no romper la procedencia de filas derivadas de una propuesta aprobada.

La migración incluida agrega las columnas, índices, relaciones y tablas EXT7 que define. Es un archivo para revisión del responsable de integración: está dirigido a `SIGES_LOCAL`, requiere compararse con el esquema de destino, respaldar la base y coordinarse con quien mantiene EXT7. **No se afirma que haya sido validado con un parser, ejecutado o aplicado a una base de datos.** Los scripts oficiales `04_Modulo_Externo.sql` y `05_Ext7_Aprobacion.sql` son precondiciones existentes del repositorio y no se duplican aquí.

## Incorporación al proyecto principal

1. Copiar las carpetas de esta entrega sobre la raíz del proyecto principal, revisando diferencias antes de reemplazar archivos.
2. En `AdministracionSoluciones.Api/Program.cs`, `AdministracionSoluciones/Program.cs`, `AdministracionSoluciones.React/src/App.jsx` y `AppLayout`, combinar los registros/rutas SOL con los existentes. No reemplazar el host completo: deben conservarse autenticación, TAR1, USR3 y otras rutas.
3. Mantener `MessageDialog` y los componentes React compartidos sin quitar las funcionalidades que ya usan TAR1/USR3.
4. Confirmar que el API referencia Entities, Repository y Services, y que la DI registra los repositorios/servicios usados por los endpoints.
5. Configurar secretos y `VITE_API_BASE_URL` con los mecanismos locales/de despliegue del equipo; no guardarlos en este paquete.
6. Revisar `BaseDatos/06_Ext7_Migracion_SIGES_LOCAL.sql` con el responsable de base de datos y EXT7 antes de decidir su aplicación. No aplicarla directamente por copiar la carpeta.
7. Ejecutar `dotnet run --project PruebasSOL1SOL2/PruebasSOL1SOL2.csproj` desde la raíz del proyecto integrado. La comprobación con MySQL requiere un entorno y esquema compatibles.

## Exclusiones

No se incluyen cambios exclusivos de TAR1/USR3, archivos WordPress, datos de prueba, volcados, configuraciones personales, secretos, `bin`, `obj` ni `node_modules`. Los archivos anfitriones compartidos incluidos conservan el contenido necesario para fusionar SOL; deben integrarse por comparación, no sobrescriberse sin revisión. En la copia de entrega de `AppLayout.jsx` se corrigió únicamente el import de `getStoredUser` para apuntar al `apiClient.js` existente; no cambia el comportamiento ni agrega lógica nueva. El proyecto principal debe conservar ambos servicios compartidos.


