# Uso de Inteligencia Artificial — SIVEPP

En cumplimiento del entregable *«Descripción explícita del uso de IA»*, este documento detalla **en qué se usó la IA, qué se generó con su ayuda, cómo se validó y qué se ajustó**.

## 1. Herramienta utilizada

| Herramienta | Modelo | Modo de uso |
|---|---|---|
| **Claude Code** (app de escritorio de Anthropic) | Claude Opus 5.5 | Asistente de programación con acceso al repositorio local: genera código, ejecuta comandos (`dotnet`, `npm`, `git`), corre pruebas y opera un navegador para verificar la UI |

## 2. Forma de trabajo

El desarrollo se hizo **por fases pequeñas y verificables**. Al terminar cada fase, el autor revisaba el resultado y autorizaba la siguiente:

| Fase | Contenido | Commit |
|---|---|---|
| 1 | Estructura de la solución (.NET 8, Clean Architecture) | `chore: estructura inicial…` |
| 2 | Dominio, EF Core + Identity, migraciones, semilla | `feat: dominio, persistencia…` |
| 3 | JWT, CRUD de catálogo, manejo de errores, Swagger, Serilog | `feat: autenticación JWT…` |
| 4 | Servicio interno, integración protegida, flujo de órdenes | `feat: servicio interno de órdenes…` |
| 5 | Pruebas unitarias y de integración | `test: pruebas unitarias…` |
| 6 | Frontend Angular + Angular Material | `feat: frontend Angular 22…` |
| 7 | Documentación y archivo `.http` | `docs: …` |
| 9 | Docker Compose, imágenes y logins SQL de mínimo privilegio | `feat: ejecución completa con Docker…` |

Los commits en los que participó la IA llevan el trailer `Co-Authored-By: Claude`.

## 3. Decisiones tomadas por el autor (no delegadas a la IA)

La IA propuso opciones con sus pros y contras; **la decisión final fue del autor**:

- Nombre y propósito del sistema (SIVEPP, productos peruanos) y prefijo `Jarasoft.*` para los proyectos (PascalCase).
- **Clean Architecture sin MediatR**, principios SOLID, Angular con Angular Material y un frontend sencillo.
- ASP.NET Core Identity + JWT para autenticación.
- SQL Server local, en la instancia `JARASOFTSERVER`, y luego Docker/DockerHub.
- **Estrategia de datos del servicio interno:** leer precios y stock directamente de la BD en solo lectura, en lugar de recibirlos de la API o consultarla de vuelta.
- Publicación en GitHub (`netrevolutions`).
- Revisión y aprobación de cada fase antes de continuar.

## 4. Qué se generó con ayuda de IA

| Área | Generado con IA |
|---|---|
| Backend | Estructura de proyectos y referencias, entidades de dominio, configuraciones de EF Core, migración, `DbInitializer`, servicios de aplicación, validadores, repositorios, `UnitOfWork`, Identity/JWT, `GlobalExceptionHandler`, controllers, servicio interno completo, cliente HTTP resiliente, correlación y health checks |
| Pruebas | Pruebas unitarias e infraestructura de integración (`WebApplicationFactory` con dos hosts, SQLite, `IModelCustomizer` para `rowversion`) |
| Frontend | Servicios de API, autenticación, guards, interceptores, pantallas y estilos |
| Documentación | README, este documento, `ARCHITECTURE.md` y archivo `.http` |

## 5. Cómo se validó la salida de la IA

No se aceptó código sin verificarlo. En cada fase:

1. **Compilación sin warnings:** se trataron los warnings de los analizadores (`AnalysisLevel latest-recommended`) en lugar de ignorarlos.
2. **Pruebas automatizadas:** 35 unitarias + 17 de integración en backend y 5 en frontend, todas en verde.
3. **Pruebas end-to-end manuales contra la base real:** scripts que recorrieron cada endpoint con los casos felices y de error (401, 403, 409, 422, 503), verificando códigos HTTP, mensajes y efectos en la BD (stock descontado, auditoría, datos semilla) mediante consultas SQL directas.
4. **Revisión de logs:** se confirmó que los códigos HTTP registrados eran los reales y que el `CorrelationId` aparecía en ambos servicios.
5. **Verificación visual del frontend** en el navegador: login con ambos roles, registro de orden válida, orden rechazada por stock, historial, categorías y bloqueo de pantallas de administración para el operador.

## 6. Errores de la IA detectados en la verificación y corregidos

Estos problemas se encontraron **al probar** (no los detectó la compilación) y se corrigieron antes de cerrar cada fase:

| # | Problema detectado | Corrección |
|---|---|---|
| 1 | El log registraba como **500** respuestas que en realidad eran 401 o 400, por el orden de los middlewares y un log duplicado de .NET 8 | Request logging antes del manejador de excepciones; se silenció el log duplicado de `ExceptionHandlerMiddleware` |
| 2 | Cadena de conexión del servicio interno con la palabra clave inválida `ApplicationName` (SqlClient exige `Application Name`) | Corrección de la cadena. Sirvió además para confirmar que la API respondía 503 y no 500 |
| 3 | Con el servicio interno caído, la API tardaba **15 s** en responder: en Windows, una conexión rechazada en `localhost` tarda unos 2 s por cada dirección (IPv6 e IPv4), sumados a los reintentos | URL interna `127.0.0.1`, un solo reintento y circuit breaker con umbral bajo. Resultado: unos 4 s la primera vez y 15 ms con el circuito abierto |
| 4 | Fechas devueltas sin la `Z` de UTC: el navegador las mostraba con 5 h de desfase | Convención de EF Core que marca todas las fechas como UTC al leerlas |
| 5 | En algunas pantallas, el menú lateral tapaba el contenido porque los estilos de Material cargaban después de los globales | Uso de la variable CSS del componente (`--mat-sidenav-container-width`) |
| 6 | Tras agregar una línea en «Nueva orden», el formulario mostraba un error de validación vacío | `resetForm()` en lugar de `reset()`, que también limpia el estado «enviado» |
| 7 | Un script de prueba en PowerShell 5.1 leyó mal los acentos y creó datos basura («CafÃ©…») | Script guardado con BOM UTF-8 y limpieza de los datos de prueba |
| 8 | En Docker, el segundo `docker compose up` fallaba: SQL Server se declaraba listo antes de terminar de recuperar la base existente | `init.sh` espera a que `SIVEPP` acepte conexiones; se verificó con dos recreaciones seguidas |
| 9 | El login devolvía un mensaje distinto si la cuenta estaba bloqueada, lo que revelaba que el correo existía. Se detectó al repasar el código después de la entrega | Mismo mensaje en todos los casos; el motivo real queda solo en el log |
| 10 | Al editar un producto ganaba el último en guardar: se podía pisar otra edición o restaurar stock ya vendido. Se detectó en el mismo repaso | El `RowVersion` viaja al frontend como `version` y la API responde 409 si cambió; se verificó contra SQL Server y en la UI |

## 7. Ajustes solicitados por el autor tras probar la solución

Con los contenedores en ejecución, el autor probó el acceso a la base de datos con SQL Server Management Studio (SSMS) y pidió los siguientes cambios. La IA los redactó y el autor los aprobó.

| # | Qué motivó el cambio | Ajuste solicitado | Commit |
|---|---|---|---|
| 1 | El autor pidió probar la conexión con SSMS. El servidor documentado por la IA (`localhost,14330`) no respondía: el puerto se publica solo en IPv4 y Windows resuelve `localhost` primero como IPv6 | Corregir el README a `127.0.0.1,14330` | `550fdce` |
| 2 | El autor se conectó con SSMS usando los datos corregidos y la opción *Trust Server Certificate* | Actualizar el README: guía de conexión campo por campo y solución de los dos errores encontrados | `7504ad5` |
| 3 | El proyecto se entrega para evaluar su arquitectura, y el evaluador necesita acceder sin buscar las claves en los archivos de configuración | Documentar los usuarios y contraseñas de prueba de la aplicación y de la base de datos, con los permisos de cada uno | `5498b6c` |

## 8. Criterio general

La IA aceleró la escritura de código repetitivo y la exploración de alternativas. El criterio de diseño, la definición del alcance y la aceptación de cada entregable fueron responsabilidad del autor, quien puede explicar y defender cada parte de la solución en la sustentación.
