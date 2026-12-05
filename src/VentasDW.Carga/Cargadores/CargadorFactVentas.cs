using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;
using VentasDW.Carga.Infraestructura;
using VentasDW.Carga.Modelos;

namespace VentasDW.Carga.Cargadores;

/// <summary>
/// Carga FactVentas desde ventas.csv (datos ficticios). Solo entran las ventas válidas
/// cuya fecha, cliente, producto y método de pago existen en sus dimensiones; el resto se
/// descarta y se cuenta en la bitácora. Es idempotente: IdVentaOrigen es único.
/// </summary>
public sealed class CargadorFactVentas(BaseDatos bd, IOptions<OpcionesCarga> op) : ICargadorDimension
{
    public string Dimension => "FactVentas";
    public int Orden => 6;

    public async Task<ResultadoCarga> CargarAsync(CancellationToken ct)
    {
        var filas = await LectorCsv.LeerAsync<VentaCsv>(op.Value.ArchivoVentas, ct);
        var t = new DataTable();
        t.Columns.Add("IdVenta", typeof(int));
        t.Columns.Add("Fecha", typeof(DateTime));
        t.Columns.Add("IdCliente", typeof(int));
        t.Columns.Add("IdProducto", typeof(int));
        t.Columns.Add("MetodoPago", typeof(string));
        t.Columns.Add("Cantidad", typeof(int));
        t.Columns.Add("PrecioUnitario", typeof(decimal));
        t.Columns.Add("Descuento", typeof(decimal));

        var vistos = new HashSet<int>();
        foreach (var f in filas)
        {
            // Reglas de calidad antes del staging: id único, cantidad y precio válidos, descuento no mayor al subtotal.
            if (f.IdVenta <= 0 || !vistos.Add(f.IdVenta)) continue;
            if (f.Cantidad <= 0 || f.PrecioUnitario < 0 || f.Descuento < 0 || f.Descuento > f.Cantidad * f.PrecioUnitario) continue;
            t.Rows.Add(f.IdVenta, f.Fecha.Date, f.IdCliente, f.IdProducto, f.MetodoPago.Trim().ToUpperInvariant(),
                       f.Cantidad, f.PrecioUnitario, f.Descuento);
        }

        await using var cn = await bd.AbrirAsync(ct);
        await using var tx = (SqlTransaction)await cn.BeginTransactionAsync(ct);
        await BaseDatos.CargarStagingAsync(cn, tx, "stg.Venta", t, op.Value.TamanoLote, ct);

        // Ventas que ya estaban en el hecho (en una segunda ejecución no son descartes, ya están cargadas).
        await using var previas = new SqlCommand(
            "SELECT COUNT(*) FROM stg.Venta s WHERE EXISTS (SELECT 1 FROM dw.FactVentas x WHERE x.IdVentaOrigen = s.IdVenta);", cn, tx);
        var existentes = Convert.ToInt32(await previas.ExecuteScalarAsync(ct));

        // Solo cruzan las ventas con fecha, cliente, producto y método de pago existentes; el miembro desconocido (-1) no se usa.
        await using var cmd = new SqlCommand("""
            INSERT INTO dw.FactVentas (FechaKey, ClienteKey, ProductoKey, MetodoPagoKey, IdVentaOrigen, Cantidad, PrecioUnitario, Descuento)
            SELECT f.FechaKey, c.ClienteKey, p.ProductoKey, m.MetodoPagoKey, s.IdVenta, s.Cantidad, s.PrecioUnitario, s.Descuento
            FROM stg.Venta s
            JOIN dw.DimFecha f       ON f.Fecha = s.Fecha AND f.FechaKey > 0
            JOIN dw.DimCliente c     ON c.IdClienteOrigen = s.IdCliente AND c.ClienteKey > 0
            JOIN dw.DimProducto p    ON p.IdProductoOrigen = s.IdProducto AND p.ProductoKey > 0
            JOIN dw.DimMetodoPago m  ON m.Codigo = s.MetodoPago
            WHERE NOT EXISTS (SELECT 1 FROM dw.FactVentas x WHERE x.IdVentaOrigen = s.IdVenta);
            SELECT @@ROWCOUNT;
            """, cn, tx);
        var insertadas = Convert.ToInt32(await cmd.ExecuteScalarAsync(ct));
        await tx.CommitAsync(ct);
        // Descartadas = no pasaron la validación o no cruzaron con alguna dimensión.
        return new ResultadoCarga(Dimension, filas.Count, insertadas, 0, filas.Count - insertadas - existentes);
    }
}
