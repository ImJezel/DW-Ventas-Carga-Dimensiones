# Resumen para el PDF · Carga de hechos · DW_Ventas_Jezel

Jezel Erislander Pujols Batista · 2025-2067 · Electiva 1 · Prof. Francis Ramírez · Sección 2026-C-3 · ITLA

- Fecha de ejecución: 2026-12-04, primera carga a las 23:38:32 y segunda a las 23:38:38 (hora local, según `dw.BitacoraCarga`).
- Servidor: `.\SQLEXPRESS` · Base: `DW_Ventas_Jezel` · App: Worker Service .NET 9 `VentasDW.Carga` (net9.0).

> **Datos ficticios.** `Datos/ventas.csv` (1,000 filas) son DATOS DE PRUEBA. La clase nunca entregó ventas, pagos ni precios. Se generaron con semilla fija a partir de los 500 clientes y 200 productos reales de la clase (columna `Origen = FICTICIO`). No representan ventas reales.

## 1. Identificación del hecho

`dw.FactVentas`
- Grano: una fila por línea de venta (un producto vendido a un cliente en una fecha con un método de pago).
- Claves foráneas: `FechaKey` → DimFecha, `ClienteKey` → DimCliente, `ProductoKey` → DimProducto, `MetodoPagoKey` → DimMetodoPago.
- Clave de origen: `IdVentaOrigen` (índice único `UX_FactVentas_IdVentaOrigen`).
- Medidas: `Cantidad`, `PrecioUnitario`, `Descuento` y `Total` (columna calculada PERSISTED = Cantidad × PrecioUnitario − Descuento).

## 2. Proceso funcional

1. Origen: `ventas.csv`, leído con CsvHelper (`CargadorFactVentas`, orden 6, después de las 5 dimensiones).
2. Validación en C# antes de staging: IdVenta > 0 y no repetido, Cantidad > 0, PrecioUnitario ≥ 0, 0 ≤ Descuento ≤ Cantidad × PrecioUnitario. Lo que no pasa no entra.
3. Staging: `TRUNCATE stg.Venta` + `SqlBulkCopy`, dentro de una transacción.
4. Cruce con las 4 dimensiones con `JOIN` (fecha, cliente por IdClienteOrigen, producto por IdProductoOrigen, método por Codigo). No se usa el miembro desconocido -1.
5. Inserción sin duplicados: `WHERE NOT EXISTS` sobre `IdVentaOrigen` + índice único.
6. Bitácora: `dw.BitacoraCarga` con leídas, insertadas y descartadas.
7. CHECKs en el hecho: Cantidad > 0, PrecioUnitario ≥ 0, Descuento entre 0 y el subtotal.

## 3. "Solo lo necesario": resultados reales

| Ejecución | Leídas | Insertadas | Descartadas |
|---|---|---|---|
| 1.ª | 1,000 | 1,000 | 0 |
| 2.ª (idempotencia) | 1,000 | 0 | 0 |

- Las dimensiones salieron con 0 insertadas y 0 actualizadas en ambas ejecuciones (ya estaban cargadas).
- `SELECT COUNT(*) FROM dw.FactVentas` = **1,000** · Unidades vendidas = 2,104 · Venta total = 4,671,725.00 DOP.
- Ventas sin cruce con dimensiones (`VentasSinCruce`) = **0**.
- Descartadas = 0 porque los datos ficticios se generaron limpios y con claves existentes; las reglas siguen activas. En la 2.ª ejecución las 1,000 ya cargadas no se cuentan como descartadas.

## 4. Consultas de análisis (sobre datos ficticios)

Por método de pago:

| Método | Ventas | Total DOP |
|---|---|---|
| Pago en efectivo | 482 | 2,250,330.00 |
| Tarjeta de crédito o débito | 317 | 1,389,117.50 |
| Transferencia bancaria | 201 | 1,032,277.50 |

Por categoría:

| Categoría | Ventas | Total DOP |
|---|---|---|
| Juguetes | 244 | 1,226,535.00 |
| Hogar | 224 | 1,037,850.00 |
| Ropa | 176 | 973,930.00 |
| Electrónica | 202 | 772,275.00 |
| Deportes | 154 | 661,135.00 |

Por año:

| Año | Ventas | Total DOP |
|---|---|---|
| 2025 | 542 | 2,591,705.00 |
| 2026 | 458 | 2,080,020.00 |

## 5. Evidencias (`evidencias/`)

- `carga_facts_1.txt`, `carga_facts_2.txt`: salida de las dos ejecuciones.
- `verificacion_dimensiones.txt`: `sql/02_verificacion.sql`.
- `verificacion_facts.txt`: `sql/04_verificacion_facts.sql`.
- `bitacora_facts.txt`: `SELECT * FROM dw.BitacoraCarga WHERE Dimension='FactVentas'` (Id 16 y 22).
- Se conservan `carga_1.txt`, `carga_2.txt` y `verificacion.txt` de la carga de dimensiones.

## 6. Cambios al código y problemas

- No se cambió el código entregado: compiló sin advertencias ni errores y funcionó a la primera.
- Se ejecutó `dotnet build` y luego `dotnet run --no-build` (mismo programa, solo para separar la compilación de la salida guardada).
- Problemas: ninguno.
