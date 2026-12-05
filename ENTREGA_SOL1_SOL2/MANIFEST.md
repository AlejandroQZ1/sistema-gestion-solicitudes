# Manifiesto de ENTREGA_SOL1_SOL2

Cada ruta del paquete conserva la ruta relativa del repositorio original `C:\Users\ALEJANDRO\Documents\sistema-gestion-solicitudes`, salvo `README.md` y `MANIFEST.md`, que se crean aquí a solicitud del usuario.

| Archivo incluido | Procedencia |
|---|---|
| `README.md` | Nuevo en la carpeta de entrega; documentación solicitada para SOL1/SOL2. |
| `MANIFEST.md` | Nuevo en la carpeta de entrega; manifiesto solicitado. |
| `AdministracionSoluciones.Api/AdministracionSoluciones.Api.csproj` | `AdministracionSoluciones.Api/AdministracionSoluciones.Api.csproj` |
| `AdministracionSoluciones.Api/Program.cs` | `AdministracionSoluciones.Api/Program.cs` |
| `AdministracionSoluciones.Api/SolicitudAdministracionEndpoints.cs` | `AdministracionSoluciones.Api/SolicitudAdministracionEndpoints.cs` |
| `AdministracionSoluciones.Api/DesgloseEndpoints.cs` | `AdministracionSoluciones.Api/DesgloseEndpoints.cs` |
| `AdministracionSoluciones.Api/Entities/ModelosSolicitud.cs` | `AdministracionSoluciones.Api/Entities/ModelosSolicitud.cs` |
| `AdministracionSoluciones.Entities/Desglose.cs` | `AdministracionSoluciones.Entities/Desglose.cs` |
| `AdministracionSoluciones.Entities/Resultado.cs` | `AdministracionSoluciones.Entities/Resultado.cs` |
| `AdministracionSoluciones.Repository/DesgloseRepository.cs` | `AdministracionSoluciones.Repository/DesgloseRepository.cs` |
| `AdministracionSoluciones.Repository/IDesgloseRepository.cs` | `AdministracionSoluciones.Repository/IDesgloseRepository.cs` |
| `AdministracionSoluciones.Services/Abstract/IDesgloseService.cs` | `AdministracionSoluciones.Services/Abstract/IDesgloseService.cs` |
| `AdministracionSoluciones.Services/DesgloseService.cs` | `AdministracionSoluciones.Services/DesgloseService.cs` |
| `AdministracionSoluciones.Services/SolicitudService.cs` | `AdministracionSoluciones.Services/SolicitudService.cs` |
| `AdministracionSoluciones/Program.cs` | `AdministracionSoluciones/Program.cs` |
| `AdministracionSoluciones.React/src/App.jsx` | `AdministracionSoluciones.React/src/App.jsx` |
| `AdministracionSoluciones.React/src/components/AppLayout.css` | `AdministracionSoluciones.React/src/components/AppLayout.css` |
| `AdministracionSoluciones.React/src/components/AppLayout.jsx` | `AdministracionSoluciones.React/src/components/AppLayout.jsx` |
| `AdministracionSoluciones.React/src/components/MessageDialog.jsx` | `AdministracionSoluciones.React/src/components/MessageDialog.jsx` |
| `AdministracionSoluciones.React/src/components/Pagination.jsx` | `AdministracionSoluciones.React/src/components/Pagination.jsx` |
| `AdministracionSoluciones.React/src/pages/BreakdownFormPage.jsx` | `AdministracionSoluciones.React/src/pages/BreakdownFormPage.jsx` |
| `AdministracionSoluciones.React/src/pages/BreakdownsPage.jsx` | `AdministracionSoluciones.React/src/pages/BreakdownsPage.jsx` |
| `AdministracionSoluciones.React/src/pages/RequestFormPage.jsx` | `AdministracionSoluciones.React/src/pages/RequestFormPage.jsx` |
| `AdministracionSoluciones.React/src/pages/RequestManagementPage.jsx` | `AdministracionSoluciones.React/src/pages/RequestManagementPage.jsx` |
| `AdministracionSoluciones.React/src/services/solicitudService.js` | `AdministracionSoluciones.React/src/services/solicitudService.js` |
| `AdministracionSoluciones.React/src/assets/logo-siges.svg` | `AdministracionSoluciones.React/src/assets/logo-siges.svg` |
| `PruebasSOL1SOL2/Program.cs` | `PruebasSOL1SOL2/Program.cs` |
| `PruebasSOL1SOL2/PruebasSOL1SOL2.csproj` | `PruebasSOL1SOL2/PruebasSOL1SOL2.csproj` |
| `BaseDatos/06_Ext7_Migracion_SIGES_LOCAL.sql` | `BaseDatos/06_Ext7_Migracion_SIGES_LOCAL.sql` |

## Notas de alcance

- Los servicios `apiClient.js` y `sessionStorage.js` no se copiaron: son dependencias existentes del frontend integrado; el primero conserva un fallback localhost que el integrador debe sustituir mediante `VITE_API_BASE_URL`. Se incluyeron `Pagination.jsx` y el logotipo como recursos directos de la interfaz compartida.
- Los archivos anfitriones (`Program.cs`, `App.jsx`, `AppLayout.*` y `MessageDialog.jsx`) provienen de sus rutas originales y conservan las funcionalidades compartidas. Solo en la copia de entrega, `AppLayout.jsx` cambia el import de `getStoredUser` a `apiClient.js`, que es donde el proyecto original exporta esa función. Deben fusionarse con la rama del integrador; no reemplazar ciegamente archivos más recientes.
- No se copiaron archivos de configuración local, datos de MySQL, archivos de WordPress ni artefactos de compilación.


