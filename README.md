# DW de Ventas: carga de dimensiones

Worker Service en .NET 9 que carga las dimensiones del data warehouse `DW_Ventas_Jezel` (SQL Server) desde los archivos de origen `clients.csv` y `products.csv`.

| Dimensión | Origen | Estrategia |
|---|---|---|
| DimFecha | Generada (2024-01-01 a 2026-12-31) | Inserta solo fechas nuevas |
| DimCliente | `Datos/clients.csv` | Limpieza + staging + MERGE (SCD tipo 1) |
| DimCategoria | Valores distintos de `products.csv` | MERGE |
| DimProducto | `Datos/products.csv` | Staging + lookup de categoría + MERGE (SCD tipo 1) |
| DimMetodoPago | Valores fijos del modelo transaccional | MERGE |
| FactVentas | `Datos/ventas.csv` (**datos ficticios**) | Staging + validación + INSERT con lookup de claves; solo cruzan las ventas con dimensiones existentes; `IdVentaOrigen` único |

Cada ejecución queda registrada en `dw.BitacoraCarga`. La carga es idempotente: si se ejecuta dos veces, la segunda no inserta duplicados.

## Ejecutar

```powershell
sqlcmd -S .\SQLEXPRESS -E -b -f 65001 -I -i sql\01_crear_dw.sql
sqlcmd -S .\SQLEXPRESS -E -b -f 65001 -I -i sql\03_fact_ventas.sql
cd src\VentasDW.Carga
dotnet run
sqlcmd -S .\SQLEXPRESS -E -b -f 65001 -I -i ..\..\sql\02_verificacion.sql
sqlcmd -S .\SQLEXPRESS -E -b -f 65001 -I -i ..\..\sql\04_verificacion_facts.sql
```

> Las ventas de `Datos/ventas.csv` son ficticias (generadas para la práctica, columna `Origen = FICTICIO`). No corresponden a ventas reales.

**Autor:** Jezel Pujols (2025-2067), Electiva 1, 2026-C-3.
