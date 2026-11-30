using System;
using System.Collections.Generic;
using System.Linq;
using Entidades;
using MySql.Data.MySqlClient;

namespace Datos
{
    /// <summary> DAO de ventas: guarda cabecera, detalle y descuenta stock en una transacción </summary>
    public class VentaDAO
    {
        public int Registrar(Venta venta)
        {
            using var conexion = Conexion.Obtener(); conexion.Open();
            using var transaccion = conexion.BeginTransaction();
            try
            {
                var comandoVenta = new MySqlCommand("INSERT INTO ventas (fecha,cliente_id,total) VALUES (@fecha,@cliente_id,@total); SELECT LAST_INSERT_ID();", conexion, transaccion);
                comandoVenta.Parameters.AddWithValue("@fecha", venta.Fecha); comandoVenta.Parameters.AddWithValue("@cliente_id", venta.ClienteId); comandoVenta.Parameters.AddWithValue("@total", venta.Total);
                int ventaID = Convert.ToInt32(comandoVenta.ExecuteScalar());
                foreach (var detalle in venta.Detalles)
                {
                    var comandoDetalle = new MySqlCommand("INSERT INTO detalle_venta (venta_id,producto_codigo,cantidad,precio) VALUES (@venta_id,@producto_codigo,@cantidad,@precio)", conexion, transaccion);
                    comandoDetalle.Parameters.AddWithValue("@venta_id", ventaID); comandoDetalle.Parameters.AddWithValue("@producto_codigo", detalle.CodigoProducto);
                    comandoDetalle.Parameters.AddWithValue("@cantidad", detalle.Cantidad); comandoDetalle.Parameters.AddWithValue("@precio", detalle.Precio); comandoDetalle.ExecuteNonQuery();
                    var comandoStock = new MySqlCommand("UPDATE productos SET stock = stock - @cantidad WHERE codigo=@producto_codigo AND stock >= @cantidad", conexion, transaccion);
                    comandoStock.Parameters.AddWithValue("@cantidad", detalle.Cantidad); comandoStock.Parameters.AddWithValue("@producto_codigo", detalle.CodigoProducto);
                    if (comandoStock.ExecuteNonQuery() == 0)
                        throw new InvalidOperationException("Stock insuficiente para el producto " + detalle.CodigoProducto);
                }
                transaccion.Commit();
                return ventaID;
            }
            catch { transaccion.Rollback(); throw; }
        }

        public List<VentaReporteDTO> Reporte()
        {
            var lista = new List<VentaReporteDTO>();
            using var conexion = Conexion.Obtener(); conexion.Open();
            using var comando = new MySqlCommand("SELECT v.id,v.fecha,c.nombre,v.total FROM ventas v JOIN clientes c ON c.id=v.cliente_id ORDER BY v.fecha DESC", conexion);
            using var lector = comando.ExecuteReader();
            while (lector.Read()) lista.Add(new VentaReporteDTO { Id = lector.GetInt32(0), Fecha = lector.GetDateTime(1), Cliente = lector.GetString(2), Total = lector.GetDecimal(3) });
            return lista;
        }


        public List<DetalleVentaReporteDTO> ObtenerDetalle(int ventaId)
        {
            var lista = new List<DetalleVentaReporteDTO>();
            using var conexion = Conexion.Obtener(); conexion.Open();
            using var comando = new MySqlCommand(
                "SELECT d.producto_codigo, p.nombre, d.cantidad, d.precio " +
                "FROM detalle_venta d JOIN productos p ON p.codigo = d.producto_codigo " +
                "WHERE d.venta_id = @venta_id", conexion);
            comando.Parameters.AddWithValue("@venta_id", ventaId);
            using var lector = comando.ExecuteReader();
            while (lector.Read())
                lista.Add(new DetalleVentaReporteDTO
                {
                    CodigoProducto = lector.GetString(0),
                    NombreProducto = lector.GetString(1),
                    Cantidad = lector.GetInt32(2),
                    Precio = lector.GetDecimal(3)
                });
            return lista;
        }

        // <summary> Elimina una venta y devuelve al inventario el stock de cada producto vendido. Todo en una transacción </summary>

        public bool EliminarVenta(int idEliminar)
        {
            using (MySqlConnection conn = Conexion.Obtener())
            {
                conn.Open();

                using (MySqlTransaction transaccion = conn.BeginTransaction())
                {
                    try
                    {
                        List<DetalleVenta> lineas = new List<DetalleVenta>();
                        string querySelect = "SELECT producto_codigo, cantidad FROM detalle_venta WHERE venta_id = @id";
                        using (MySqlCommand cmdSelect = new MySqlCommand(querySelect, conn, transaccion))
                        {
                            cmdSelect.Parameters.AddWithValue("@id", idEliminar);
                            using (MySqlDataReader dr = cmdSelect.ExecuteReader())
                            {
                                while (dr.Read())
                                {
                                    DetalleVenta linea = new DetalleVenta();
                                    linea.CodigoProducto = dr.GetString("producto_codigo");
                                    linea.Cantidad = dr.GetInt32("cantidad");
                                    lineas.Add(linea);
                                }
                            }
                        }

                        // Devolver el stock de cada producto vendido

                        foreach (DetalleVenta linea in lineas)
                        {
                            string queryStock = "UPDATE productos SET stock = stock + @cantidad WHERE codigo = @codigo";
                            using (MySqlCommand cmdStock = new MySqlCommand(queryStock, conn, transaccion))
                            {
                                cmdStock.Parameters.AddWithValue("@cantidad", linea.Cantidad);
                                cmdStock.Parameters.AddWithValue("@codigo", linea.CodigoProducto);
                                cmdStock.ExecuteNonQuery();
                            }
                        }

                        string queryDetalle = "DELETE FROM detalle_venta WHERE venta_id = @id";
                        using (MySqlCommand cmdDetalle = new MySqlCommand(queryDetalle, conn, transaccion))
                        {
                            cmdDetalle.Parameters.AddWithValue("@id", idEliminar);
                            cmdDetalle.ExecuteNonQuery();
                        }

                        // Borrar la venta
                        string queryVenta = "DELETE FROM ventas WHERE id = @id";
                        int filasAfectadas;
                        using (MySqlCommand cmdVenta = new MySqlCommand(queryVenta, conn, transaccion))
                        {
                            cmdVenta.Parameters.AddWithValue("@id", idEliminar);
                            filasAfectadas = cmdVenta.ExecuteNonQuery();
                        }

                        transaccion.Commit();
                        return filasAfectadas > 0;
                    }
                    catch
                    {
                        transaccion.Rollback();
                        throw;
                    }
                }
            }
        }

        // <summary> Cambia la cantidad de una línea de la venta, ajusta el stock con la diferencia y recalcula el total. Todo en una transacción </summary>

        public bool ActualizarCantidadVenta(int idActualizar, string codigoProducto, int nuevaCantidad)
        {
            using (MySqlConnection conn = Conexion.Obtener())
            {
                conn.Open();

                using (MySqlTransaction transaccion = conn.BeginTransaction())
                {
                    try
                    {
                        int cantidadAnterior = 0;
                        bool existeLinea = false;
                        string querySelect = "SELECT cantidad FROM detalle_venta WHERE venta_id = @id AND producto_codigo = @codigo";
                        using (MySqlCommand cmdSelect = new MySqlCommand(querySelect, conn, transaccion))
                        {
                            cmdSelect.Parameters.AddWithValue("@id", idActualizar);
                            cmdSelect.Parameters.AddWithValue("@codigo", codigoProducto);
                            using (MySqlDataReader dr = cmdSelect.ExecuteReader())
                            {
                                if (dr.Read())
                                {
                                    cantidadAnterior = dr.GetInt32("cantidad");
                                    existeLinea = true;
                                }
                            }
                        }

                        if (!existeLinea)
                        {
                            transaccion.Rollback();
                            return false;
                        }

                        int diferencia = nuevaCantidad - cantidadAnterior;

                        // Ajustar el stock del producto
                        if (diferencia != 0)
                        {
                            string queryStock = "UPDATE productos SET stock = stock - @diferencia WHERE codigo = @codigo AND stock - @diferencia >= 0";
                            using (MySqlCommand cmdStock = new MySqlCommand(queryStock, conn, transaccion))
                            {
                                cmdStock.Parameters.AddWithValue("@diferencia", diferencia);
                                cmdStock.Parameters.AddWithValue("@codigo", codigoProducto);
                                int filasStock = cmdStock.ExecuteNonQuery();
                                if (filasStock == 0)
                                {
                                    throw new InvalidOperationException("Stock insuficiente para el producto " + codigoProducto);
                                }
                            }
                        }

                        string queryLinea = "UPDATE detalle_venta SET cantidad = @nuevaCantidad WHERE venta_id = @id AND producto_codigo = @codigo";
                        using (MySqlCommand cmdLinea = new MySqlCommand(queryLinea, conn, transaccion))
                        {
                            cmdLinea.Parameters.AddWithValue("@nuevaCantidad", nuevaCantidad);
                            cmdLinea.Parameters.AddWithValue("@id", idActualizar);
                            cmdLinea.Parameters.AddWithValue("@codigo", codigoProducto);
                            cmdLinea.ExecuteNonQuery();
                        }

                        List<DetalleVenta> lineas = new List<DetalleVenta>();
                        string queryLineas = "SELECT cantidad, precio FROM detalle_venta WHERE venta_id = @id";
                        using (MySqlCommand cmdLineas = new MySqlCommand(queryLineas, conn, transaccion))
                        {
                            cmdLineas.Parameters.AddWithValue("@id", idActualizar);
                            using (MySqlDataReader dr = cmdLineas.ExecuteReader())
                            {
                                while (dr.Read())
                                {
                                    DetalleVenta linea = new DetalleVenta();
                                    linea.Cantidad = dr.GetInt32("cantidad");
                                    linea.Precio = dr.GetDecimal("precio");
                                    lineas.Add(linea);
                                }
                            }
                        }
                        decimal nuevoTotal = lineas.Sum(d => d.Subtotal);

                        string queryTotal = "UPDATE ventas SET total = @total WHERE id = @id";
                        int filasAfectadas;
                        using (MySqlCommand cmdTotal = new MySqlCommand(queryTotal, conn, transaccion))
                        {
                            cmdTotal.Parameters.AddWithValue("@total", nuevoTotal);
                            cmdTotal.Parameters.AddWithValue("@id", idActualizar);
                            filasAfectadas = cmdTotal.ExecuteNonQuery();
                        }

                        transaccion.Commit();
                        return filasAfectadas > 0;
                    }
                    catch
                    {
                        transaccion.Rollback();
                        throw;
                    }
                }
            }
        }

    }
}
