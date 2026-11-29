# SIGES React

Interfaz de administración de solicitudes desarrollada con React y Vite.

## Ejecutar

```powershell
Copy-Item .env.example .env.local
npm install
npm run dev
```

La variable `VITE_API_BASE_URL` debe apuntar a la raíz versionada de la API,
por ejemplo `https://localhost:7261/api/v1`.

## Base común

- plantilla global de USR3;
- menú lateral adaptable;
- nombre e icono del sistema a la izquierda;
- nombre y avatar del usuario arriba a la derecha;
- inicio de sesión, bienvenida y mantenimiento de tareas desde Solicitudes;
- cliente HTTP común basado en `fetch`;
- lectura del token JWT desde `siges_token`.
