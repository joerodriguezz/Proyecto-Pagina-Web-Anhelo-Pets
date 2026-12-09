# Proyecto AnheloPets — Contexto

Plataforma web de la fundación **Anhelo Pets** (rescate y adopción de animales, Quepos).
Stack: **Vue 3 + Vite** (frontend, Vercel) · **.NET 10 / ASP.NET Core + EF Core** (backend, Render, Docker) · **PostgreSQL** (Supabase, esquema `anhelopets`).

_Última actualización: 24 nov 2026._

---

## Estructura

```
Backend/
  AnheloPets.slnx                 Solución (API + pruebas)
  AnheloPets.API/
    Controllers/                  Endpoints REST (/api/...)
    Services/ Repository/         Lógica de negocio y acceso a datos (EF Core)
    Data/
      AnheloPetsDbContext.cs
      AuditSaveChangesInterceptor.cs   Auditoría automática de cambios
      DesignTimeDbContextFactory.cs    Para `dotnet ef` sin levantar la API
      Migrations/                 Migraciones de EF Core
      Sql/Tables.sql, Functions.sql    Esquema base (lo usa la migración inicial)
    Filters/AuditActorFilter.cs   Rellena CreatedBy/ModifiedBy con el usuario del token
    Middleware/                   Manejo de errores (4xx/409/500 en JSON)
  AnheloPets.API.Tests/           Pruebas de integración (xUnit + PostgreSQL en Docker)
frontend/
  src/views/                      Páginas públicas
  src/views/admin/                Panel de administración (/admin, solo rol Admin)
  src/services/                   Llamadas a la API (axios)
  src/stores/                     Pinia (sesión, mascotas)
Dockerfile                        Imagen del backend (Render)
```

## Cómo correrlo

```bash
# Backend (necesita las variables de abajo, p. ej. con user-secrets)
dotnet run --project Backend/AnheloPets.API          # http://localhost:5272

# Frontend
cd frontend && npm install && npm run dev            # http://localhost:5173
#   VITE_API_BASE_URL=http://localhost:5272 (ver frontend/.env.example)

# Pruebas (requiere Docker: levantan un PostgreSQL temporal)
dotnet test Backend/AnheloPets.slnx
```

### Configuración del backend (variables de entorno / user-secrets)

| Clave | Para qué |
|---|---|
| `ConnectionStrings__DefaultConnection` | PostgreSQL (Supabase). **Nunca** en el repo. |
| `Jwt__SigningKey` | Firma de los tokens JWT. |
| `Supabase__ServiceKey` | Subida de fotos a Supabase Storage. |
| `EmailJs__PrivateKey` | (Opcional) clave privada de EmailJS. Ver "Pendientes". |

`appsettings.json` solo tiene valores no secretos (issuer/audience JWT, URL de Supabase, IDs públicos de EmailJS).

## Base de datos y migraciones

- Todo cambio de esquema se hace con **migraciones de EF Core**, no con scripts SQL sueltos.
- `BaselineExistingSchema`: en una base **vacía** crea todo el esquema (`Data/Sql/*.sql`); en una base existente (Supabase) no hace nada.
- `AddAuditLogs`: tabla `audit_logs`.

```bash
cd Backend/AnheloPets.API
ConnectionStrings__DefaultConnection="<cadena>" dotnet ef database update
dotnet ef migrations add <Nombre> --output-dir Data/Migrations     # cambio nuevo
```

Funciones SQL que usa la API: `generate_id(prefijo)` / `generate_user_id()` (IDs tipo `ANM-000001`, `USR-001`) y `fn_get_pet_catalog` (catálogo de mascotas). El resto del antiguo `routines.sql` se eliminó: era del esquema viejo y no compilaba.

## Seguridad (cómo funciona hoy)

- **JWT** en `localStorage` (`anhelo_token`). Cada petición valida además que la cuenta siga **activa** (desactivar a alguien lo saca de inmediato).
- Roles: `Admin`, `Voluntario`, `Usuario`. Todo lo de escritura y los datos personales es **solo Admin**; público: catálogo de mascotas, registro, login, donaciones y recuperación de contraseña.
- `/api/me/*` y `/api/volunteers/me`: datos del usuario autenticado, filtrados por el token.
- **Recuperar contraseña**: el código lo genera, envía y valida el backend (`PasswordResetService`, en memoria, 15 min, 5 intentos).
- **Auditoría**: el backend registra solo cada creación/edición/borrado/cambio de estado y los inicios de sesión en `audit_logs`, con el usuario real del token. El frontend solo la lee (Admin → Auditoría). Si la tabla no existe, la operación principal no falla.
- Registros duplicados (cédula, correo) devuelven 400/409 con mensaje, no 500.

## Frontend: notas

- Ya **ningún módulo guarda datos en localStorage** (solo el token de sesión).
- Salud: el tipo de registro (historial/vacuna/tratamiento) viaja como JSON en `notes` de `animal_medical_records` (no hay columna de tipo). La lectura está centralizada en `groupHealthRecordsByAnimal` (`healthServices.js`).
- Las donaciones se hacen sin cuenta; "Mis donaciones" las asocia por correo.

## Pendientes

1. **Rotar la contraseña de Supabase**: estuvo en el historial de git (`appsettings.Development.json` en commits viejos).
2. **Aplicar las migraciones en Supabase** (`dotnet ef database update`) antes o junto con el despliegue.
3. **Envío de correos desde el servidor**: recuperar contraseña necesita que EmailJS permita llamadas desde el servidor (Account → Security → "Allow EmailJS API for non-browser applications") u otro proveedor (SMTP/Resend). Hasta entonces "Olvidé mi contraseña" muestra error.
4. **Verificación de correo del registro**: el código todavía se genera y valida en el navegador (se puede saltar). Depende del punto 3.
5. Componentes muy grandes (`VoluntariosView.vue`, `MascotasAdminView.vue`, `SaludAdminView.vue`, >1.600 líneas) y sin pruebas de frontend.
6. No hay columna de tipo en `animal_medical_records` (ver Salud).
