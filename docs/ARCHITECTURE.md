# Decisiones de arquitectura y supuestos — SIVEPP

Este documento explica **qué se decidió, por qué y qué alternativas se descartaron**. También deja registrados los supuestos y la deuda técnica aceptada. Está pensado como guía para la sustentación técnica.

---

## 1. Visión general

La solución tiene cuatro componentes, los mínimos que exige el reto, sin particiones artificiales:

1. **Frontend** Angular: interfaz de usuario.
2. **API principal** .NET 8: puerta de entrada, seguridad, orquestación y persistencia.
3. **Servicio interno** .NET 8: reglas y cálculo del registro de órdenes.
4. **SQL Server**: persistencia relacional.

### Capas de la API principal (Clean Architecture)

```mermaid
flowchart TB
    Api["Jarasoft.Api<br/>controllers, middleware, configuración"] --> App
    Api --> Infra
    Infra["Jarasoft.Infrastructure<br/>EF Core, Identity/JWT, repositorios,<br/>cliente HTTP al servicio interno"] --> App
    App["Jarasoft.Application<br/>casos de uso, DTOs, validadores,<br/>puertos (interfaces)"] --> Dom["Jarasoft.Domain<br/>entidades e invariantes"]
    App --> Con["Jarasoft.Contracts<br/>contrato API ↔ servicio interno"]
    OS["Jarasoft.OrderService<br/>(proceso independiente)"] --> Con
```

**Regla de dependencias:** todo apunta hacia el dominio. `Domain` no depende de nada. `Application` define **puertos** (`IProductRepository`, `IUnitOfWork`, `IOrderProcessingClient`, `IAuthService`), e `Infrastructure` los implementa. `Api` es la raíz de composición. El servicio interno solo comparte `Contracts`, no el dominio de la API.

---

## 2. Decisiones principales

### D1. Clean Architecture en la API, sin MediatR
- **Decisión:** cuatro proyectos (Domain, Application, Infrastructure, Api) con **servicios de aplicación** explícitos (`CategoryService`, `ProductService`, `OrderAppService`).
- **Por qué:** separa las reglas de negocio de los detalles técnicos y permite probar la lógica sin base de datos ni HTTP. MediatR agrega indirección (un handler por operación, pipelines) que no aporta claridad a un dominio de este tamaño. Los servicios de aplicación se leen de arriba a abajo y se explican fácil.
- **Alternativa descartada:** CQRS con MediatR, por sobreingeniería para el alcance del reto.

### D2. Reglas de negocio en el lugar correcto
| Tipo de regla | Ubicación | Ejemplo |
|---|---|---|
| Invariantes de una entidad | **Domain** | `Product.DecreaseStock`, `Category.Deactivate`, `Order` sin ítems |
| Reglas que necesitan consultar datos | **Application** | Categoría con productos activos; producto solo en una categoría activa |
| Validación y cálculo de la orden | **Servicio interno** | Cantidades, stock, productos activos, subtotales y total |
| Formato de entrada | **Application** (FluentValidation) | Longitudes, rangos, campos obligatorios |
| Última barrera | **Base de datos** | `CHECK (Price > 0)`, `CHECK (Stock >= 0)`, índices únicos |

Los controllers son delgados: reciben el request, llaman a un servicio y devuelven el resultado. No contienen reglas.

### D3. Servicio interno como proceso independiente, comunicado por HTTP
- **Decisión:** `Jarasoft.OrderService` es una minimal API con un endpoint `POST /internal/orders/process`. Recibe productos y cantidades, y devuelve las líneas calculadas o la lista de errores.
- **Por qué HTTP/REST:** es simple, se puede probar con Swagger y `.http`, y es fácil de demostrar. Un bus de mensajes agregaría infraestructura (broker, reintentos, consistencia eventual) innecesaria para una operación síncrona en la que el usuario espera la respuesta.
- **Por qué minimal API:** el servicio tiene un solo endpoint, así que los controllers no aportarían nada. La API principal sí usa controllers porque tiene muchos endpoints agrupados por recurso.
- **Contrato explícito:** `Jarasoft.Contracts` define `ProcessOrderRequest`/`ProcessOrderResponse`, los códigos de error estables (`INSUFFICIENT_STOCK`, etc.) y los nombres de headers y rutas, compartidos por ambos lados.

### D4. Cómo obtiene el servicio interno los precios y el stock
- **Decisión:** el servicio interno **lee directamente** la tabla `Products` en modo solo lectura, con Dapper y una consulta parametrizada. La API principal es la **única que escribe**.
- **Por qué:** el reto pide que el servicio «obtenga la información necesaria para el cálculo de importes». Si la API le enviara los precios, el servicio estaría calculando con datos que le pasa el llamador, que es justamente lo que se quiere evitar. Que el servicio llamara de vuelta a la API generaría una dependencia circular.
- **Por qué Dapper y no EF Core:** solo necesita una consulta de lectura. Dapper deja explícito que el servicio no modifica datos y evita duplicar el modelo de EF.
- **Costo asumido:** ambos servicios comparten el esquema de la tabla `Products`. Se documenta como deuda técnica (§5).

### D5. Consistencia del stock: validación en el servicio interno + concurrencia optimista al guardar
Entre la validación del servicio interno y el guardado de la API puede ocurrir otra venta del mismo producto. Para que eso no deje stock negativo:
1. La API vuelve a cargar los productos y llama a `Product.DecreaseStock`, que lanza `DomainException` si el stock ya no alcanza.
2. `Products.RowVersion` (rowversion de SQL Server) es un token de concurrencia. Si otro proceso modificó el producto, EF lanza `DbUpdateConcurrencyException`, y `UnitOfWork` la traduce a **409** («el registro fue modificado; inténtalo nuevamente»).
3. La orden, su detalle y el descuento de stock se guardan en **un solo `SaveChanges`**, es decir, en una transacción.

El mismo token protege la **edición de productos**. `ProductDto.Version` expone el `RowVersion`, y el `PUT` debe devolverlo. Si ya no es el vigente, porque hubo otra edición o una venta mientras el usuario tenía el formulario abierto, la API responde **409** en lugar de sobrescribir el cambio. Sin esto, guardar un formulario antiguo podía restaurar un stock ya vendido.

- **Alternativa descartada:** bloqueos pesimistas (`UPDLOCK`), por más complejos y con peor concurrencia.

### D6. Total calculado en el backend
El frontend envía **solo** `productId` y `quantity`. El precio se toma de la base de datos en el servicio interno y se calcula `subtotal = round(precio × cantidad, 2)`. El dominio verifica además que el total sea igual a la suma de los subtotales. Si el cliente envía un campo `total`, se ignora; esto está cubierto por una prueba de integración. El detalle de la orden guarda una copia del nombre y del precio, de modo que el historial no cambia si luego se edita el producto.

### D7. Seguridad
| Aspecto | Implementación |
|---|---|
| Autenticación | ASP.NET Core Identity (hash de contraseñas, bloqueo tras 5 intentos) + JWT HMAC-SHA256 de 60 min |
| Autorización | Roles `Admin` y `Operator` con `[Authorize(Roles=...)]` en el backend; el frontend solo adapta la UI |
| Fuerza bruta | Rate limiting en el login (10 por minuto por IP) y el mismo mensaje si el correo no existe, la contraseña es incorrecta o la cuenta está bloqueada |
| Entrada | FluentValidation + invariantes del dominio + `CHECK` en la BD; consultas parametrizadas (EF y Dapper) |
| API ↔ servicio interno | API key en header, comparada en **tiempo constante** (`CryptographicOperations.FixedTimeEquals`); el servicio escucha solo en localhost |
| Secretos | Fuera del código: configuración por ambiente y variables de entorno. Los valores del repo son `DEV-ONLY`. `ValidateOnStart` impide arrancar con claves vacías o cortas |
| Token en el navegador | `sessionStorage` (se borra al cerrar la pestaña). Ver la deuda técnica sobre XSS |

- **Alternativa considerada para el servicio interno:** JWT de servicio (client credentials) o mTLS. Son más robustos, pero requieren un emisor de tokens o certificados. Para el alcance del reto, la API key con red restringida es una protección razonable y se puede explicar.

### D8. Manejo de errores centralizado
- `GlobalExceptionHandler` (`IExceptionHandler` de .NET 8) traduce excepciones a **ProblemDetails** con el código HTTP coherente: 400, 401, 404, 409, 422 y 503; el 403 lo produce el middleware de autorización.
- Las reglas de negocio se expresan con excepciones tipadas (`DomainException`, `NotFoundException`, `ConflictException`, `OrderRejectedException`, etc.), no con códigos de retorno dispersos.
- Los errores 500 no exponen detalles internos: devuelven un mensaje genérico con `traceId`.
- **422 frente a 400:** 400 indica un request mal formado; 422 indica un request válido que una regla de negocio rechaza.

### D9. Resiliencia en la llamada al servicio interno
`Microsoft.Extensions.Http.Resilience` (Polly) configura un reintento, timeout por intento (3 s), timeout total (8 s) y circuit breaker.
- **Reintentar es seguro:** el procesamiento solo lee y calcula, es idempotente.
- Si el servicio cae, la API responde **503** con un mensaje claro. Tras varias fallas el circuito se abre y responde al instante, sin hacer esperar al usuario.

### D10. Observabilidad
- **Serilog** con logs estructurados (propiedades consultables, no texto plano).
- **Correlation Id** propagado de API a servicio interno (`X-Correlation-Id`), presente en ambos logs y en `traceId` de los errores.
- **Health checks:** la API revisa la base de datos y el servicio interno; el servicio interno revisa la base de datos.

### D11. Frontend
- **Angular 22** standalone con **signals** para el estado de cada pantalla y **Angular Material** para componentes accesibles y consistentes, sin diseño gráfico a medida.
- Organización `core / layout / features / shared`, con carga diferida por pantalla.
- **Interceptores:** uno agrega el token; otro centraliza los errores, muestra el mensaje del backend y cierra sesión si recibe 401.
- **Proxy `/api` en desarrollo:** el frontend usa rutas relativas, así que no hay URLs fijas por ambiente y el mismo build sirve detrás de un reverse proxy (Docker).

### D12. Persistencia e inicialización
- EF Core 8 con configuraciones `IEntityTypeConfiguration` por entidad, migraciones versionadas y un script SQL idempotente (`database/01-schema.sql`).
- `DbInitializer` es idempotente: aplica migraciones y carga roles, usuarios y catálogo al arrancar en Development.
- Las fechas se guardan en **UTC**. Una convención de EF las marca como UTC al leerlas, y el frontend las muestra en hora local.

### D13. Estrategia de pruebas
- **Unitarias:** las reglas críticas (servicio interno y dominio), que es lo que más riesgo tiene, y la orquestación de los servicios de aplicación con dobles de prueba.
- **Integración:** ambos hosts reales con `WebApplicationFactory`, comunicados por HTTP en memoria con API key real. Así se prueba la integración que exige el reto, no una simulación. Usan SQLite in-memory para que las pruebas no dependan de un SQL Server instalado.
- **Sin metas artificiales de cobertura:** cada prueba verifica un comportamiento concreto.

### D14. Contenedores
- **Arranque ordenado:** SQL Server → `db-init` → servicio interno → API → frontend. Cada paso espera al health check del anterior, no un tiempo fijo.
- **Mínimo privilegio en la base:** `db-init` aplica `database/01-schema.sql` con `sa` y crea dos logins. `sivepp_api` lee y escribe datos, pero no puede modificar el esquema. `sivepp_orders_reader` solo tiene `SELECT` sobre `Products`; se descartó `db_datareader` porque también le daría acceso a `AspNetUsers`. Así, la regla «el servicio interno no escribe» la garantiza el motor y no solo el código.
- **Costo asumido:** al agregar una migración hay que regenerar `database/01-schema.sql`, porque en Docker la API no tiene permisos para aplicarla.
- **Redes separadas:** el frontend solo alcanza a la API; no ve el servicio interno ni SQL Server. El servicio interno no publica puertos, y los demás se publican solo en `127.0.0.1`.
- **nginx como reverse proxy:** sirve Angular y reenvía `/api`, por lo que el navegador usa un solo origen. Informa la IP real del cliente para que el rate limiting del login no trate a todos los usuarios como uno.
- **Imágenes:** compilación multi-stage, ejecución con usuario sin privilegios y sin `appsettings.Development.json`. Los secretos llegan por variables de entorno desde `.env`, que no se versiona.
- **`ASPNETCORE_ENVIRONMENT=Development` en Compose:** habilita Swagger para la revisión. Se cambia con `API_ENVIRONMENT=Production`.

---

## 3. Supuestos adoptados

1. **Órdenes sin cliente:** el reto no define entidad Cliente; la orden registra el usuario que la creó (auditoría).
2. **Estado de la orden:** al registrarse queda `Registered`. `Cancelled` existe en el modelo, pero anular órdenes (y devolver el stock) está fuera de alcance.
3. **Desactivar en lugar de eliminar:** categorías y productos no se borran físicamente, se desactivan, para preservar la integridad del historial de órdenes.
4. **Estrategia para categorías con productos activos:** se **rechaza** la desactivación (422). No se desactivan los productos en cascada, porque sería un efecto lateral sorpresivo para el usuario.
5. **Una línea por producto:** el servicio interno rechaza productos duplicados en la misma orden (`DUPLICATE_PRODUCT`). El frontend agrupa las cantidades automáticamente.
6. **Visibilidad de órdenes:** ambos roles ven todas las órdenes (historial básico).
7. **Moneda:** soles (PEN), con 2 decimales y redondeo `MidpointRounding.AwayFromZero`.
8. **Filtro de fechas:** el frontend convierte el día local a instantes UTC; la API filtra en UTC.
9. **Productos activos:** cualquier usuario autenticado puede consultar el catálogo; solo Admin lo modifica.

---

## 4. Lo que deliberadamente NO se hizo (y por qué)

| No se hizo | Motivo |
|---|---|
| Microservicios con base de datos propia, mensajería o API Gateway | Exceden el tamaño del reto, que pide expresamente no sobredimensionar |
| Refresh tokens | Un token de 60 min con re-login es suficiente para el alcance; ver mejoras |
| Patrón Specification o repositorio genérico | Los repositorios concretos por agregado son más claros con pocas consultas |
| AutoMapper | El mapeo manual a DTOs son pocas líneas, explícitas y fáciles de depurar |

---

## 5. Deuda técnica aceptada y mejoras con más tiempo

| Deuda o mejora | Impacto | Propuesta |
|---|---|---|
| El servicio interno comparte el esquema de `Products` | Un cambio de esquema afecta a ambos servicios | Vista SQL `vw_ProductCatalog` como contrato de lectura, o réplica de solo lectura |
| En desarrollo sin Docker, ambos servicios usan la misma credencial (Windows) | El servicio interno podría escribir si su código cambiara | Resuelto en Docker con logins separados (D14); se puede replicar en local |
| Docker sin HTTPS | Tráfico en claro, limitado a `localhost` | TLS en el reverse proxy al desplegar en un servidor |
| API key estática entre servicios | Rotarla requiere redeploy | JWT de servicio (client credentials) o mTLS; secretos en un vault (Azure Key Vault) |
| Token JWT en `sessionStorage` | Expuesto ante un XSS | Cookie `HttpOnly` + `SameSite` con patrón BFF; refresh tokens con rotación |
| El login responde más rápido si el correo no existe o la cuenta está bloqueada, porque no calcula el hash | Midiendo tiempos se podría inferir qué correos existen; el rate limiting lo dificulta | Calcular siempre un hash, aunque el usuario no exista |
| La edición de categorías no controla versión | Si dos administradores renombran la misma, gana el último | Aplicar el mismo `rowversion` de productos |
| Sin anulación de órdenes | No se puede revertir una venta | Endpoint de anulación con devolución de stock y auditoría |
| Auditoría solo «quién y cuándo» | No guarda el valor anterior | Tabla de historial de cambios (audit trail) o temporal tables de SQL Server |
| Sin pruebas E2E del frontend | El flujo UI se probó manualmente | Playwright para el recorrido login → orden → detalle |
| Sin CI | Las pruebas se corren a mano | GitHub Actions: build + `dotnet test` + `ng test` en cada push |
| Observabilidad básica | Logs en consola | OpenTelemetry (trazas distribuidas) exportado a Seq, Jaeger o Application Insights |

---

## 6. Puertos y configuración por ambiente

| Clave | API | Servicio interno | Notas |
|---|---|---|---|
| Conexión BD | `ConnectionStrings:SivepDb` | `ConnectionStrings:CatalogDb` | Por variable de entorno en Docker |
| JWT | `Jwt:Issuer`, `Jwt:Audience`, `Jwt:SigningKey`, `Jwt:ExpirationMinutes` | — | `SigningKey` de 32+ caracteres |
| Servicio interno | `OrderService:BaseUrl`, `OrderService:ApiKey` | `InternalApi:ApiKey` | Ambas claves deben coincidir |
| Inicialización BD | `Database:InitializeOnStartup` | — | `true` solo en Development |
| CORS | `Cors:AllowedOrigins` | — | `http://localhost:4200` |
| Usuarios semilla | `Seed:Admin:*`, `Seed:Operator:*` | — | Solo para desarrollo y revisión |
