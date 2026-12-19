# SIVEPP — Sistema de Ventas de Productos Peruanos

**Autor:** Jose Rodriguez Arruela

Aplicación full stack para la gestión de **catálogo (categorías y productos) y órdenes de venta**, construida como prueba técnica con una arquitectura multi-servicio:

- **Frontend:** Angular 22 + Angular Material.
- **API principal:** .NET 8, con Clean Architecture, ASP.NET Core Identity y JWT.
- **Servicio interno:** .NET 8; valida y calcula las órdenes.
- **Base de datos:** SQL Server, con EF Core, migraciones y datos semilla.

> Documentos complementarios:
> - [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md): decisiones de arquitectura, supuestos y deuda técnica.
> - [docs/AI-USAGE.md](docs/AI-USAGE.md): uso de IA durante el desarrollo.
> - [backend/src/Jarasoft.Api/Jarasoft.Api.http](backend/src/Jarasoft.Api/Jarasoft.Api.http): recorrido completo de la API listo para ejecutar.

---

## 1. Arquitectura en una mirada

```mermaid
flowchart LR
    U([Usuario]) --> W["Frontend Angular<br/>:4200"]
    W -- "HTTP + JWT<br/>/api/*" --> A["API principal<br/>Jarasoft.Api :5080"]
    A -- "HTTP + X-Internal-Api-Key<br/>+ X-Correlation-Id" --> S["Servicio interno<br/>Jarasoft.OrderService :5090"]
    A -- "EF Core (lectura/escritura)" --> DB[(SQL Server<br/>SIVEPP)]
    S -- "Dapper (solo lectura)" --> DB
```

| Componente | Responsabilidad |
|---|---|
| **Frontend** (`frontend/sivepp-web`) | Login y manejo del token; pantallas de categorías, productos, registro de orden, historial y detalle; validaciones de formulario y estados de carga. Solo consume la API principal. |
| **API principal** (`Jarasoft.Api`) | Autenticación y autorización por roles. Expone los endpoints, orquesta el flujo de órdenes y persiste. Centraliza el manejo de errores (ProblemDetails), los logs y la auditoría. |
| **Servicio interno** (`Jarasoft.OrderService`) | Valida la estructura de la orden, las cantidades, la existencia, el estado y el stock de cada producto. Obtiene los precios vigentes y calcula subtotales y total. No escribe en la base de datos. |
| **Base de datos** (SQL Server) | Guarda las entidades funcionales y los datos de Identity. Se inicializa de forma reproducible con migraciones y semilla. |

### Flujo principal: registrar una orden

```mermaid
sequenceDiagram
    actor U as Usuario
    participant W as Frontend
    participant A as API principal
    participant S as Servicio interno
    participant DB as SQL Server

    U->>W: Agrega productos y cantidades
    W->>A: POST /api/orders {items} + JWT
    A->>A: Autentica, autoriza y valida el formato
    A->>S: POST /internal/orders/process + API key
    S->>DB: SELECT precios, stock y estado (solo lectura)
    S-->>A: Válida: líneas, subtotales y total<br/>o inválida: lista de errores
    alt orden rechazada
        A-->>W: 422 con errores (p. ej. INSUFFICIENT_STOCK)
    else orden válida
        A->>DB: Descuenta stock (rowversion) y guarda la orden y su detalle en 1 transacción
        A-->>W: 201 con el detalle calculado en backend
    end
```

---

## Inicio rápido con Docker

Es la forma más corta de ver la aplicación completa. Solo necesitas **Docker Desktop** (o Docker Engine con Compose v2) con unos 4 GB de memoria disponibles; no hace falta instalar .NET, Node ni SQL Server.

```powershell
git clone https://github.com/NetRevolutions/SIVEPP.git
cd SIVEPP
Copy-Item .env.example .env
docker compose up -d --build
```

> Para usar las imágenes ya publicadas en DockerHub en lugar de compilar, cambia el último comando por `docker compose pull` y luego `docker compose up -d --no-build`.

| Qué | URL |
|---|---|
| **Aplicación** | http://localhost:8080 |
| Swagger de la API | http://localhost:8081/swagger |
| Estado de los servicios | http://localhost:8081/health |
| SQL Server | `127.0.0.1,14330` (ver «Conectarse con SSMS») |

El servicio interno no publica ningún puerto: solo la API lo alcanza, dentro de la red de Docker.

```powershell
docker compose logs -f api orderservice   # logs de ambos servicios
docker compose down                       # detiene todo y conserva los datos
docker compose down -v                    # detiene todo y BORRA la base de datos
```

### Credenciales de prueba

> Son valores de **demostración**, publicados a propósito para facilitar la evaluación. Solo sirven en el entorno local: los puertos se publican en `127.0.0.1`. Se definen en `.env.example` y deben cambiarse en cualquier otro ambiente.

**Usuarios de la aplicación** (http://localhost:8080 y Swagger)

| Rol | Usuario | Contraseña | Permisos |
|---|---|---|---|
| Admin | `admin@sivepp.pe` | `Admin#2026` | Administrar categorías y productos; registrar y consultar órdenes |
| Operator | `operador@sivepp.pe` | `Operador#2026` | Consultar el catálogo; registrar y consultar órdenes |

**Usuarios de la base de datos** (SQL Server de Docker, `127.0.0.1,14330`, base `SIVEPP`)

| Usuario | Contraseña | Variable en `.env` | Quién lo usa | Permisos |
|---|---|---|---|---|
| `sa` | `DemoOnly-Sa-2026` | `SA_PASSWORD` | Inicialización (`db-init`) y administración | Control total |
| `sivepp_api` | `DemoOnly-Api-2026` | `API_DB_PASSWORD` | API principal | Leer y escribir datos, sin modificar el esquema |
| `sivepp_orders_reader` | `DemoOnly-Reader-2026` | `READER_DB_PASSWORD` | Servicio interno | Solo leer `dbo.Products` |

Sin Docker, la base usa autenticación de Windows y no requiere estos usuarios.

### Conectarse con SSMS a la base de Docker

| Campo | Valor |
|---|---|
| Server Name | `127.0.0.1,14330` (con coma; no uses `localhost`, porque el puerto se publica solo en IPv4) |
| Authentication | SQL Server Authentication |
| User Name | `sa` |
| Password | `DemoOnly-Sa-2026` |
| Database Name | `SIVEPP` |
| Encrypt | Mandatory |
| Trust Server Certificate | Marcado (el contenedor usa un certificado autofirmado) |

Para comprobar los permisos mínimos, conéctate como `sivepp_orders_reader`: puede leer `dbo.Products`, pero no `dbo.AspNetUsers` ni modificar datos.

Las secciones 2 y 3 explican la ejecución **sin** Docker, para desarrollo.

---

## 2. Prerrequisitos

| Herramienta | Versión | Comprobar |
|---|---|---|
| .NET SDK | **8.0.1xx o superior dentro de .NET 8**; `global.json` fija 8.0.134 con roll-forward | `dotnet --list-sdks` |
| SQL Server | 2019+ (Developer o Express) o **LocalDB** | `sqllocaldb info` |
| Node.js | 22 LTS o 24 (probado con 24.15) | `node -v` |
| npm | 10+ | `npm -v` |
| IDE (opcional) | Visual Studio 2022 17.12+ o VS Code | — |

No necesitas instalar Angular CLI ni `dotnet-ef` de forma global. `ng` se usa desde `node_modules`, y `dotnet-ef` es una herramienta local del repositorio (`.config/dotnet-tools.json`).

---

## 3. Puesta en marcha local (paso a paso)

### 3.1 Clonar el repositorio

```powershell
git clone https://github.com/netrevolutions/SIVEPP.git
cd SIVEPP
dotnet tool restore
```

### 3.2 Configurar la cadena de conexión

Por defecto se usa la instancia `localhost\JARASOFTSERVER` con autenticación de Windows. **Si tu instancia es otra**, cambia la cadena en estos **dos** archivos:

- `backend/src/Jarasoft.Api/appsettings.Development.json` → `ConnectionStrings:SivepDb`
- `backend/src/Jarasoft.OrderService/appsettings.Development.json` → `ConnectionStrings:CatalogDb`

Ejemplos de valores:

| Instancia | Cadena de conexión |
|---|---|
| LocalDB (viene con Visual Studio) | `Server=(localdb)\\MSSQLLocalDB;Database=SIVEPP;Trusted_Connection=True;TrustServerCertificate=True` |
| Instancia por defecto | `Server=localhost;Database=SIVEPP;Trusted_Connection=True;TrustServerCertificate=True` |
| Usuario SQL | `Server=localhost;Database=SIVEPP;User Id=sa;Password=<tu-clave>;TrustServerCertificate=True` |

> Alternativa sin editar archivos: define variables de entorno antes de ejecutar, por ejemplo `$env:ConnectionStrings__SivepDb="..."` y `$env:ConnectionStrings__CatalogDb="..."`.

**No necesitas crear la base de datos.** Al arrancar en Development, la API aplica las migraciones y carga los datos semilla; el proceso es idempotente. Si prefieres hacerlo a mano:

```powershell
dotnet ef database update -p backend/src/Jarasoft.Infrastructure -s backend/src/Jarasoft.Api
```

También está disponible el script SQL idempotente [database/01-schema.sql](database/01-schema.sql).

### 3.3 Levantar el backend (API + servicio interno)

**Opción A: Visual Studio.** Abre `SIVEPP.sln`, elige el perfil de arranque **«Api + OrderService»** (definido en `SIVEPP.slnLaunch`) y presiona F5.

**Opción B: terminal.** Usa dos consolas, desde la raíz del repositorio:

```powershell
dotnet run --project backend/src/Jarasoft.OrderService
```

```powershell
dotnet run --project backend/src/Jarasoft.Api
```

| Servicio | URL | Swagger |
|---|---|---|
| API principal | http://localhost:5080 | http://localhost:5080/swagger |
| Servicio interno | http://localhost:5090 | http://localhost:5090/swagger |

Para verificar: http://localhost:5080/health debe responder `"status":"Healthy"` en la base de datos y en el servicio interno.

### 3.4 Levantar el frontend

```powershell
cd frontend/sivepp-web
npm install
npm start
```

Abre **http://localhost:4200**. En desarrollo, el frontend llama a rutas relativas `/api/*`, y el proxy de Angular (`proxy.conf.json`) las reenvía a la API en `:5080`.

### 3.5 Usuarios de prueba

| Rol | Usuario | Contraseña | Permisos |
|---|---|---|---|
| **Admin** | `admin@sivepp.pe` | `Admin#2026` | CRUD de categorías y productos; registrar y consultar órdenes |
| **Operator** | `operador@sivepp.pe` | `Operador#2026` | Consultar el catálogo; registrar y consultar órdenes |

> Son credenciales **de desarrollo**, definidas en `appsettings.Development.json` (sección `Seed`), no en el código.

### 3.6 Datos semilla pensados para la revisión

La semilla carga 6 categorías y 13 productos peruanos. Algunos permiten probar reglas de negocio directamente:

| Dato | Para probar |
|---|---|
| Categoría **«Temporada Navideña»** (inactiva, sin productos) | Que no se puedan crear productos en una categoría inactiva |
| Categoría **«Café y Cacao»** (con productos activos) | Que no se pueda desactivar una categoría con productos activos |
| Producto **«Toritos de Pucará»** (stock 0) | El rechazo de una orden por stock insuficiente |
| Producto **«Mate burilado»** (inactivo) | El rechazo de una orden con un producto inactivo |

---

## 4. Endpoints principales

Todos requieren JWT (`Authorization: Bearer <token>`), salvo el login y `/health`. La documentación interactiva está en Swagger.

| Método | Ruta | Rol | Descripción |
|---|---|---|---|
| POST | `/api/auth/login` | Anónimo | Devuelve un JWT (límite: 10 intentos por minuto por IP) |
| GET | `/api/auth/me` | Autenticado | Datos del usuario del token |
| GET | `/api/categories?includeInactive=` | Autenticado | Lista de categorías |
| GET | `/api/categories/{id}` | Autenticado | Detalle |
| POST / PUT | `/api/categories`, `/api/categories/{id}` | Admin | Crear y editar |
| PATCH | `/api/categories/{id}/deactivate`, `/activate` | Admin | Desactivar y activar |
| GET | `/api/products?search=&categoryId=&isActive=&page=&pageSize=` | Autenticado | Búsqueda filtrada y paginada |
| GET | `/api/products/{id}` | Autenticado | Detalle |
| POST / PUT | `/api/products`, `/api/products/{id}` | Admin | Crear y editar. El PUT exige la `version` obtenida al consultar el producto |
| PATCH | `/api/products/{id}/deactivate`, `/activate` | Admin | Desactivar y activar |
| GET | `/api/orders?fromDate=&toDate=&status=&page=&pageSize=` | Autenticado | Historial paginado (fechas en UTC) |
| GET | `/api/orders/{id}` | Autenticado | Detalle con ítems |
| POST | `/api/orders` | Autenticado | Registrar una orden: `{"items":[{"productId":1,"quantity":2}]}` |
| GET | `/health` | Anónimo | Estado de la API, la BD y el servicio interno |
| POST | `:5090/internal/orders/process` | API key | **Interno**: validación y cálculo; no lo consume el frontend |

### Respuestas de error (ProblemDetails, RFC 7807)

| HTTP | Cuándo |
|---|---|
| 400 | Datos de entrada inválidos (detalle por campo en `errors`) |
| 401 | Sin token, token inválido o expirado, o credenciales incorrectas |
| 403 | El rol no tiene permiso |
| 404 | Recurso inexistente |
| 409 | Nombre duplicado o conflicto de concurrencia (el producto cambió por otra edición o una venta) |
| 422 | Regla de negocio incumplida; en órdenes, `errors` trae `code` y `message` por cada problema |
| 503 | El servicio interno no está disponible |

Toda respuesta incluye `traceId`, igual al header `X-Correlation-Id`, que sirve para buscar la solicitud en los logs de **ambos** servicios.

**Códigos de error de órdenes:** `EMPTY_ORDER`, `TOO_MANY_ITEMS`, `INVALID_QUANTITY`, `DUPLICATE_PRODUCT`, `PRODUCT_NOT_FOUND`, `PRODUCT_INACTIVE`, `INSUFFICIENT_STOCK`.

---

## 5. Reglas de negocio y dónde viven

| Regla | Dónde se aplica |
|---|---|
| No registrar una orden sin ítems | Servicio interno (`OrderProcessor`) y dominio (`Order`) |
| Cantidades mayores a cero | Servicio interno, dominio (`OrderItem`) y `CHECK` en la BD |
| Stock suficiente | Servicio interno (validación). Al guardar, el dominio (`Product.DecreaseStock`) y el `rowversion` protegen contra ventas simultáneas |
| No sobrescribir cambios simultáneos de un producto | `ProductService.UpdateAsync` compara la `version` enviada; el `rowversion` cubre el instante del guardado |
| Total calculado en backend | Servicio interno. El cliente solo envía producto y cantidad; si manda un total, se ignora |
| No desactivar una categoría con productos activos | Dominio (`Category.Deactivate`), con consulta previa en `CategoryService` |
| Producto solo en una categoría activa | `ProductService` (al crear, cambiar de categoría o reactivar) |
| Auditoría (fecha y usuario de creación y modificación) | `AuditableEntityInterceptor` (EF Core), automática en cada guardado |

---

## 6. Pruebas

```powershell
# Backend: 35 unitarias + 17 de integración (no requieren SQL Server ni servicios levantados)
dotnet test SIVEPP.sln
```

```powershell
# Frontend: pruebas unitarias con Vitest
npm --prefix frontend/sivepp-web test -- --watch=false
```

- **Unitarias** (`Jarasoft.UnitTests`): invariantes del dominio, reglas del `OrderProcessor` (orden vacía, cantidades, stock, productos inactivos, inexistentes o duplicados, cálculo de importes) y servicios de aplicación con dobles de prueba (NSubstitute).
- **Integración** (`Jarasoft.IntegrationTests`): levantan en memoria **los dos hosts reales**, que se comunican por HTTP con la API key verdadera, sobre una base SQLite in-memory con la semilla. Cubren autenticación, roles, catálogo, el flujo de órdenes de punta a punta, la protección del servicio interno y la correlación.

---

## 7. Estructura del repositorio

```
SIVEPP/
├─ SIVEPP.sln / SIVEPP.slnLaunch      Solución y perfil de arranque múltiple (VS)
├─ global.json                        Fija el SDK de .NET 8
├─ Directory.Build.props              Configuración común (net8.0, nullable, analizadores)
├─ database/01-schema.sql             Script SQL idempotente generado desde las migraciones
├─ docs/                              Arquitectura y uso de IA
├─ docker-compose.yml / .env.example  Entorno completo en contenedores
├─ docker/sql/                        Creación de la BD y logins con mínimo privilegio
├─ backend/
│  ├─ src/
│  │  ├─ Jarasoft.Domain              Entidades, invariantes, DomainException
│  │  ├─ Jarasoft.Application         Casos de uso, DTOs, validadores, puertos (interfaces)
│  │  ├─ Jarasoft.Infrastructure      EF Core, Identity/JWT, repositorios, cliente HTTP al servicio interno
│  │  ├─ Jarasoft.Api                 Controllers, middleware de errores y correlación, Swagger
│  │  ├─ Jarasoft.Contracts           Contrato API ↔ servicio interno
│  │  └─ Jarasoft.OrderService        Servicio interno (minimal API)
│  └─ tests/
│     ├─ Jarasoft.UnitTests
│     └─ Jarasoft.IntegrationTests
└─ frontend/sivepp-web                Angular 22 + Angular Material
   └─ src/app/
      ├─ core/   (api, auth, http, ui)   Servicios, guards, interceptores, utilidades
      ├─ layout/                         Estructura principal (toolbar + menú)
      ├─ features/                       login, categories, products, orders
      └─ shared/                         Componentes reutilizables
```

---

## 8. Seguridad (resumen)

- Toda la aplicación requiere autenticación. JWT firmado con HMAC-SHA256, con validación de emisor, audiencia y expiración.
- Roles `Admin` y `Operator` aplicados en el backend con `[Authorize(Roles = ...)]`. El frontend solo oculta opciones; nunca decide permisos.
- Política de contraseñas de Identity, bloqueo de cuenta tras 5 intentos fallidos, mismo mensaje ante credenciales incorrectas o cuenta bloqueada, y rate limiting en el login.
- Validación robusta en el backend con FluentValidation, invariantes del dominio y `CHECK` en la base de datos.
- **Comunicación entre servicios:** API key compartida en el header `X-Internal-Api-Key`, comparada en tiempo constante. El servicio interno escucha solo en localhost y nunca lo llama el frontend.
- **Secretos:** la clave JWT, la API key y las credenciales semilla se leen de configuración. Los valores del repositorio están marcados `DEV-ONLY`; en otros ambientes se definen por variables de entorno (`Jwt__SigningKey`, `OrderService__ApiKey`, `InternalApi__ApiKey`). Se validan al arrancar: mínimo 32 caracteres.

## 9. Observabilidad

- Logs estructurados con **Serilog**, con el usuario y el `CorrelationId` en cada entrada.
- `X-Correlation-Id` se propaga de la API al servicio interno y se devuelve en la respuesta.
- Health checks: `/health` en la API (base de datos y servicio interno) y en el servicio interno (base de datos).
- El cliente HTTP es resiliente (reintento, timeouts y circuit breaker): si el servicio interno cae, la API responde 503 rápido y se recupera sola cuando el servicio vuelve.

## 10. Solución de problemas

| Síntoma | Causa probable y solución |
|---|---|
| La API no arranca: «Falta la cadena de conexión» o error de SQL | Revisa la sección 3.2 y que la instancia de SQL Server esté en ejecución |
| `/health` muestra `order-service: Unhealthy` | Levanta `Jarasoft.OrderService` en el puerto 5090 |
| Registrar una orden devuelve 503 | Igual que el caso anterior: el servicio interno no responde |
| Visual Studio se detiene en `orderService.CreateAsync(...)` con `ExternalServiceUnavailableException` | Solo se inició la API. Elige el perfil **«Api + OrderService»** en el desplegable de inicio (o *Configurar proyectos de inicio → Varios proyectos de inicio*). La pausa ocurre porque la excepción la captura el middleware `GlobalExceptionHandler` y no tu código; con F5 la API responde 503 normalmente |
| El frontend muestra «No se pudo conectar con el servidor» | La API no está en el puerto 5080 |
| Docker: `Falta SA_PASSWORD` | No existe el archivo `.env`: ejecuta `Copy-Item .env.example .env` |
| SSMS: «The certificate chain was issued by an authority that is not trusted» | Marca **Trust Server Certificate** en el diálogo de conexión |
| SSMS: no encuentra el servidor de Docker | Usa `127.0.0.1,14330` en lugar de `localhost,14330` |
| Docker: `port is already allocated` | Cambia `WEB_PORT`, `API_PORT` o `SQL_PORT` en `.env` |
| Docker: `Login failed for user 'sa'` tras cambiar `SA_PASSWORD` | La clave de `sa` se fija al crear el volumen. Vuelve a la anterior o ejecuta `docker compose down -v` (borra los datos) |
| Error de certificado al conectar a SQL | Agrega `TrustServerCertificate=True` a la cadena de conexión |
