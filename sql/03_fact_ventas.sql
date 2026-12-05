/* FactVentas · Jezel Pujols 2025-2067 · Electiva 1
   Prepara el área de staging de ventas, la clave única de la venta de origen y las reglas del hecho.
   Se ejecuta una vez, después de 01_crear_dw.sql y antes de dotnet run. */
USE DW_Ventas_Jezel;
SET QUOTED_IDENTIFIER ON;
GO
IF OBJECT_ID('stg.Venta') IS NULL
CREATE TABLE stg.Venta (
    IdVenta        INT           NOT NULL,
    Fecha          DATE          NOT NULL,
    IdCliente      INT           NOT NULL,
    IdProducto     INT           NOT NULL,
    MetodoPago     VARCHAR(15)   NOT NULL,
    Cantidad       INT           NOT NULL,
    PrecioUnitario DECIMAL(12,2) NOT NULL,
    Descuento      DECIMAL(12,2) NOT NULL
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_FactVentas_IdVentaOrigen')
    CREATE UNIQUE INDEX UX_FactVentas_IdVentaOrigen ON dw.FactVentas (IdVentaOrigen);
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_FactVentas_Cantidad')
    ALTER TABLE dw.FactVentas ADD CONSTRAINT CK_FactVentas_Cantidad CHECK (Cantidad > 0);
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_FactVentas_Precio')
    ALTER TABLE dw.FactVentas ADD CONSTRAINT CK_FactVentas_Precio CHECK (PrecioUnitario >= 0);
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_FactVentas_Descuento')
    ALTER TABLE dw.FactVentas ADD CONSTRAINT CK_FactVentas_Descuento CHECK (Descuento >= 0 AND Descuento <= Cantidad * PrecioUnitario);
GO
