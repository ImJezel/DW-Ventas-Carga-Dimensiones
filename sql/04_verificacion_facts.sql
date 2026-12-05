USE DW_Ventas_Jezel;
GO
-- Conteo del hecho y totales
SELECT COUNT(*) AS FilasFact, SUM(Cantidad) AS Unidades, SUM(Total) AS VentaTotalDOP FROM dw.FactVentas;

-- Ventas que no cruzaron con dimensiones (no deben existir en el hecho)
SELECT COUNT(*) AS VentasSinCruce
FROM stg.Venta s
LEFT JOIN dw.FactVentas f ON f.IdVentaOrigen = s.IdVenta
WHERE f.FactVentaKey IS NULL;

-- Ventas por método de pago
SELECT m.Descripcion, COUNT(*) AS Ventas, SUM(f.Total) AS TotalDOP
FROM dw.FactVentas f JOIN dw.DimMetodoPago m ON m.MetodoPagoKey = f.MetodoPagoKey
GROUP BY m.Descripcion ORDER BY TotalDOP DESC;

-- Ventas por categoría
SELECT c.Nombre AS Categoria, COUNT(*) AS Ventas, SUM(f.Total) AS TotalDOP
FROM dw.FactVentas f
JOIN dw.DimProducto p ON p.ProductoKey = f.ProductoKey
JOIN dw.DimCategoria c ON c.CategoriaKey = p.CategoriaKey
GROUP BY c.Nombre ORDER BY TotalDOP DESC;

-- Ventas por año
SELECT d.Anio, COUNT(*) AS Ventas, SUM(f.Total) AS TotalDOP
FROM dw.FactVentas f JOIN dw.DimFecha d ON d.FechaKey = f.FechaKey
GROUP BY d.Anio ORDER BY d.Anio;

-- Bitácora de la última ejecución del hecho
SELECT TOP 5 * FROM dw.BitacoraCarga WHERE Dimension = 'FactVentas' ORDER BY IdBitacora DESC;
