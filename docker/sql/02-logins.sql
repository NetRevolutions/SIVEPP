-- Logins con el mínimo privilegio. $(API_DB_PASSWORD) y $(READER_DB_PASSWORD) son variables de entorno que lee sqlcmd.
-- ALTER LOGIN en cada ejecución mantiene la clave sincronizada con el archivo .env.
SET NOCOUNT ON;

-- API principal: lee y escribe datos, pero no puede modificar el esquema.
IF SUSER_ID(N'sivepp_api') IS NULL
    CREATE LOGIN sivepp_api WITH PASSWORD = N'$(API_DB_PASSWORD)', DEFAULT_DATABASE = SIVEPP;
ELSE
    ALTER LOGIN sivepp_api WITH PASSWORD = N'$(API_DB_PASSWORD)';

IF USER_ID(N'sivepp_api') IS NULL
    CREATE USER sivepp_api FOR LOGIN sivepp_api;

ALTER ROLE db_datareader ADD MEMBER sivepp_api;
ALTER ROLE db_datawriter ADD MEMBER sivepp_api;

-- Servicio interno: solo SELECT sobre Products. db_datareader le daría acceso también a AspNetUsers.
IF SUSER_ID(N'sivepp_orders_reader') IS NULL
    CREATE LOGIN sivepp_orders_reader WITH PASSWORD = N'$(READER_DB_PASSWORD)', DEFAULT_DATABASE = SIVEPP;
ELSE
    ALTER LOGIN sivepp_orders_reader WITH PASSWORD = N'$(READER_DB_PASSWORD)';

IF USER_ID(N'sivepp_orders_reader') IS NULL
    CREATE USER sivepp_orders_reader FOR LOGIN sivepp_orders_reader;

GRANT SELECT ON dbo.Products TO sivepp_orders_reader;
GO
