/* =====================================================================
   Servicios Galgo - SCRIPT UNICO Y COMPLETO de la base de datos GalgoDb

   Reemplaza a los tres scripts anteriores (GalgoDb.sql,
   GalgoDb_Actualizacion_Abonos_Roles.sql y GalgoDb_Limpieza_Reportes.sql):
   con ejecutar SOLO este archivo se crea la base completa.

   Tablas: Usuarios, Vehiculos, Citas, CitaServicios, Abonos, Facturas, FacturaItems

   Reglas de unicidad:
   - Usuarios.Correo   : UNICO (UQ_Usuarios_Correo).
   - Usuarios.Telefono : UNICO (UX_Usuarios_Telefono). Indice filtrado porque el
                         administrador maestro no tiene telefono (NULL).
   - Vehiculos.Placa   : UNICA (UQ_Vehiculos_Placa). La placa vive en su propia
                         tabla Vehiculos: una placa pertenece a un solo cliente y
                         el mismo vehiculo puede volver al taller muchas veces
                         (cada visita es una cita que apunta al vehiculo).
   La API guarda el telefono solo con sus 8 digitos (sin "+507") y la placa en
   mayusculas sin espacios ni guiones, para que la unicidad no se pueda esquivar
   escribiendo el mismo dato con otro formato.

   Otras notas:
   - El administrador inicial NO se crea aqui: lo crea la API al arrancar
     (con el hash BCrypt de la clave configurada en appsettings / user-secrets).
   - Los codigos GAL-0001 y FAC-0001 son columnas calculadas a partir del Id,
     asi no hay duplicados ni saltos por concurrencia.
   - ON DELETE CASCADE: al borrar un cliente la base borra sus vehiculos, y con
     ellos sus citas, servicios, abonos y factura (con los items de la factura).
   - Los reportes (CSV y resumen) los arma la API con una consulta propia: no
     hay vista ni procedimiento almacenado de reportes.

   ATENCION: si ya existe una base llamada GalgoDb, este script la ELIMINA
   con todos sus datos y la crea de nuevo.

   Como ejecutarlo: abrirlo en SQL Server Management Studio, conectado a la
   instancia que use ConnectionStrings:GalgoDb de appsettings.json, y presionar F5.
   Requiere SQL Server 2016 o superior.
   ===================================================================== */

USE master;
GO

IF DB_ID(N'GalgoDb') IS NOT NULL
BEGIN
    -- Cierra cualquier conexion abierta (por ejemplo, la API en ejecucion) y elimina la base.
    ALTER DATABASE GalgoDb SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE GalgoDb;
END
GO

CREATE DATABASE GalgoDb;
GO

USE GalgoDb;
GO

-- Necesarios para columnas calculadas persistidas e indices filtrados.
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

/* ---------------------------------------------------------------------
   USUARIOS (clientes, administrador maestro y personal del taller)
   Roles: cliente | admin (maestro: todos los permisos y crea al personal) |
          recepcion | mecanico | caja (personal creado por el maestro)
   --------------------------------------------------------------------- */
CREATE TABLE dbo.Usuarios
(
    Id        INT IDENTITY(1,1) NOT NULL,
    Rol       NVARCHAR(10)      NOT NULL,
    Nombre    NVARCHAR(60)      NOT NULL,
    Apellido  NVARCHAR(60)      NOT NULL,
    Correo    NVARCHAR(150)     NOT NULL,
    Telefono  NVARCHAR(20)      NULL,       -- 8 digitos (lo normaliza la API); NULL solo el maestro
    ClaveHash NVARCHAR(100)     NOT NULL,   -- hash BCrypt (60 caracteres), nunca la clave
    CreadoEn  DATETIME2(0)      NOT NULL CONSTRAINT DF_Usuarios_CreadoEn DEFAULT SYSDATETIME(),
    CONSTRAINT PK_Usuarios PRIMARY KEY (Id),
    CONSTRAINT UQ_Usuarios_Correo UNIQUE (Correo),
    CONSTRAINT CK_Usuarios_Rol CHECK (Rol IN (N'cliente', N'admin', N'recepcion', N'mecanico', N'caja')),
    CONSTRAINT CK_Usuarios_Correo CHECK (Correo LIKE N'%_@_%._%'),
    -- Exactamente 8 digitos (numero de Panama). La API quita el "+507", espacios y guiones.
    CONSTRAINT CK_Usuarios_Telefono CHECK (
        Telefono IS NULL
        OR (LEN(Telefono) = 8 AND Telefono NOT LIKE N'%[^0-9]%'))
);
GO

-- Un telefono no puede pertenecer a dos cuentas. Filtrado: varios NULL (el maestro) no chocan entre si.
CREATE UNIQUE INDEX UX_Usuarios_Telefono ON dbo.Usuarios (Telefono)
    WHERE Telefono IS NOT NULL;
GO

/* ---------------------------------------------------------------------
   VEHICULOS (cada vehiculo pertenece a un cliente; la placa es unica)
   Se registra la primera vez que el cliente pide una cita con esa placa.
   --------------------------------------------------------------------- */
CREATE TABLE dbo.Vehiculos
(
    Id        INT IDENTITY(1,1) NOT NULL,
    ClienteId INT               NOT NULL,
    Placa     NVARCHAR(12)      NOT NULL,   -- mayusculas, sin espacios ni guiones (lo normaliza la API)
    Marca     NVARCHAR(40)      NOT NULL,
    Color     NVARCHAR(30)      NOT NULL,
    CreadoEn  DATETIME2(0)      NOT NULL CONSTRAINT DF_Vehiculos_CreadoEn DEFAULT SYSDATETIME(),
    CONSTRAINT PK_Vehiculos PRIMARY KEY (Id),
    CONSTRAINT UQ_Vehiculos_Placa UNIQUE (Placa),
    CONSTRAINT FK_Vehiculos_Usuarios FOREIGN KEY (ClienteId)
        REFERENCES dbo.Usuarios (Id) ON DELETE CASCADE,
    -- Solo letras A-Z y numeros (comparacion binaria: no acepta minusculas ni tildes).
    CONSTRAINT CK_Vehiculos_Placa CHECK (
        LEN(Placa) >= 2 AND Placa COLLATE Latin1_General_BIN NOT LIKE N'%[^A-Z0-9]%')
);
GO

CREATE INDEX IX_Vehiculos_ClienteId ON dbo.Vehiculos (ClienteId);
GO

/* ---------------------------------------------------------------------
   CITAS (cada cita es una visita de un vehiculo; el cliente es el dueno del vehiculo)
   --------------------------------------------------------------------- */
CREATE TABLE dbo.Citas
(
    Id          INT IDENTITY(1,1) NOT NULL,
    -- GAL-0001, GAL-0002... (si el Id pasa de 9999 se muestra completo)
    Codigo      AS (N'GAL-' + CASE WHEN Id < 10000
                                   THEN RIGHT(N'0000' + CAST(Id AS NVARCHAR(10)), 4)
                                   ELSE CAST(Id AS NVARCHAR(10)) END) PERSISTED NOT NULL,
    VehiculoId  INT               NOT NULL,
    Tipo        NVARCHAR(12)      NOT NULL,
    Fecha       DATE              NOT NULL,
    Hora        TIME(0)           NOT NULL,
    Descripcion NVARCHAR(500)     NOT NULL,
    Estado      NVARCHAR(20)      NOT NULL CONSTRAINT DF_Citas_Estado DEFAULT N'Pendiente',
    Nota        NVARCHAR(300)     NOT NULL CONSTRAINT DF_Citas_Nota DEFAULT N'',
    CreadaEn    DATETIME2(0)      NOT NULL CONSTRAINT DF_Citas_CreadaEn DEFAULT SYSDATETIME(),
    CONSTRAINT PK_Citas PRIMARY KEY (Id),
    CONSTRAINT FK_Citas_Vehiculos FOREIGN KEY (VehiculoId)
        REFERENCES dbo.Vehiculos (Id) ON DELETE CASCADE,
    CONSTRAINT CK_Citas_Tipo CHECK (Tipo IN (N'revision', N'reparacion', N'adicionales')),
    CONSTRAINT CK_Citas_Estado CHECK (Estado IN (N'Pendiente', N'Confirmada', N'En revisión',
        N'En reparación', N'Esperando refacción', N'Completada', N'Cancelada')),
    -- Las citas son en punto (08:00, 09:00...).
    CONSTRAINT CK_Citas_Hora CHECK (DATEPART(MINUTE, Hora) = 0 AND DATEPART(SECOND, Hora) = 0)
);
GO

CREATE INDEX IX_Citas_VehiculoId ON dbo.Citas (VehiculoId);
CREATE INDEX IX_Citas_Fecha      ON dbo.Citas (Fecha);

-- Una sola cita activa por fecha y hora (las canceladas liberan la hora).
CREATE UNIQUE INDEX UX_Citas_FechaHora_Activas ON dbo.Citas (Fecha, Hora)
    WHERE Estado <> N'Cancelada';
GO

/* ---------------------------------------------------------------------
   CITASERVICIOS (servicios marcados en cada cita; el catalogo vive en la API y el sitio)
   --------------------------------------------------------------------- */
CREATE TABLE dbo.CitaServicios
(
    Id       INT IDENTITY(1,1) NOT NULL,
    CitaId   INT               NOT NULL,
    Servicio NVARCHAR(100)     NOT NULL,
    CONSTRAINT PK_CitaServicios PRIMARY KEY (Id),
    CONSTRAINT UQ_CitaServicios_CitaServicio UNIQUE (CitaId, Servicio),
    CONSTRAINT FK_CitaServicios_Citas FOREIGN KEY (CitaId)
        REFERENCES dbo.Citas (Id) ON DELETE CASCADE
);
GO

/* ---------------------------------------------------------------------
   ABONOS (solicitud de abono para comprar una refaccion o insumo cuando el
   cliente decide que el taller la compre). Estados: Solicitado -> Recibido,
   o Anulado (el cliente la compra por su cuenta o se devuelve el dinero).
   Los abonos Recibidos se descuentan del total en la factura de la cita.
   --------------------------------------------------------------------- */
CREATE TABLE dbo.Abonos
(
    Id             INT IDENTITY(1,1) NOT NULL,
    CitaId         INT               NOT NULL,
    Articulo       NVARCHAR(200)     NOT NULL,   -- refaccion o insumo que se va a comprar
    Cantidad       INT               NOT NULL,
    PrecioUnitario DECIMAL(10,2)     NOT NULL,   -- costo de cada unidad
    Monto          DECIMAL(10,2)     NOT NULL,   -- abono que se le pide al cliente (no mayor al costo)
    Estado         NVARCHAR(12)      NOT NULL CONSTRAINT DF_Abonos_Estado DEFAULT N'Solicitado',
    SolicitadoEn   DATETIME2(0)      NOT NULL CONSTRAINT DF_Abonos_SolicitadoEn DEFAULT SYSDATETIME(),
    RecibidoEn     DATETIME2(0)      NULL,
    CONSTRAINT PK_Abonos PRIMARY KEY (Id),
    CONSTRAINT FK_Abonos_Citas FOREIGN KEY (CitaId)
        REFERENCES dbo.Citas (Id) ON DELETE CASCADE,
    CONSTRAINT CK_Abonos_Cantidad CHECK (Cantidad > 0),
    CONSTRAINT CK_Abonos_Precio CHECK (PrecioUnitario > 0),
    CONSTRAINT CK_Abonos_Monto CHECK (Monto > 0 AND Monto <= Cantidad * PrecioUnitario),
    CONSTRAINT CK_Abonos_Estado CHECK (Estado IN (N'Solicitado', N'Recibido', N'Anulado'))
);
GO

CREATE INDEX IX_Abonos_CitaId ON dbo.Abonos (CitaId);
GO

/* ---------------------------------------------------------------------
   FACTURAS
   --------------------------------------------------------------------- */
CREATE TABLE dbo.Facturas
(
    Id              INT IDENTITY(1,1) NOT NULL,
    Numero          AS (N'FAC-' + CASE WHEN Id < 10000
                                       THEN RIGHT(N'0000' + CAST(Id AS NVARCHAR(10)), 4)
                                       ELSE CAST(Id AS NVARCHAR(10)) END) PERSISTED NOT NULL,
    CitaId          INT               NOT NULL,
    Fecha           DATE              NOT NULL,
    AplicaItbms     BIT               NOT NULL,
    Subtotal        DECIMAL(12,2)     NOT NULL,
    Itbms           DECIMAL(12,2)     NOT NULL,
    Total           DECIMAL(12,2)     NOT NULL,
    EnvioSolicitado DATETIME2(0)      NULL,   -- cuando el cliente pidio recibirla por correo
    EnviadaFecha    DATETIME2(0)      NULL,   -- cuando la API la envio por correo
    CONSTRAINT PK_Facturas PRIMARY KEY (Id),
    CONSTRAINT UQ_Facturas_Cita UNIQUE (CitaId),   -- una sola factura por cita
    CONSTRAINT FK_Facturas_Citas FOREIGN KEY (CitaId)
        REFERENCES dbo.Citas (Id) ON DELETE CASCADE,
    -- Misma regla que la API: no se emite una factura en cero.
    CONSTRAINT CK_Facturas_Montos CHECK (Subtotal > 0 AND Itbms >= 0 AND Total = Subtotal + Itbms)
);
GO

CREATE TABLE dbo.FacturaItems
(
    Id          INT IDENTITY(1,1) NOT NULL,
    FacturaId   INT               NOT NULL,
    Descripcion NVARCHAR(200)     NOT NULL,
    Cantidad    INT               NOT NULL,
    Precio      DECIMAL(10,2)     NOT NULL,
    CONSTRAINT PK_FacturaItems PRIMARY KEY (Id),
    CONSTRAINT FK_FacturaItems_Facturas FOREIGN KEY (FacturaId)
        REFERENCES dbo.Facturas (Id) ON DELETE CASCADE,
    CONSTRAINT CK_FacturaItems_Cantidad CHECK (Cantidad > 0),
    CONSTRAINT CK_FacturaItems_Precio CHECK (Precio >= 0)
);
GO

CREATE INDEX IX_FacturaItems_FacturaId ON dbo.FacturaItems (FacturaId);
GO

/* ---------------------------------------------------------------------
   Verificacion: la base queda vacia (sin usuarios) hasta que la API
   arranque por primera vez y cree al administrador inicial.
   --------------------------------------------------------------------- */
SELECT t.name AS Tabla, SUM(p.rows) AS Filas
FROM sys.tables AS t
INNER JOIN sys.partitions AS p ON p.object_id = t.object_id AND p.index_id IN (0, 1)
GROUP BY t.name
ORDER BY t.name;
GO
