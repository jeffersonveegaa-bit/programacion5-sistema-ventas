using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using Entidades;
using Negocio;

namespace Presentacion
{
    /// <summary> Consulta ventas con su detalle; filtra por cliente y fechas. </summary>
    public class FrmConsultaVentas : Form
    {
        private readonly TextBox txtCliente = new();
        private readonly DateTimePicker dtpDesde = new() { Format = DateTimePickerFormat.Short, ShowCheckBox = true, Checked = false };
        private readonly DateTimePicker dtpHasta = new() { Format = DateTimePickerFormat.Short, ShowCheckBox = true, Checked = false };
        private readonly Label lblResumen = new() { AutoSize = true, Margin = new Padding(0, 6, 0, 0) };
        private readonly DataGridView gridVentas = new();
        private readonly DataGridView gridDetalle = new();
        

        // Lista completa de ventas traída de la base; los filtros trabajan sobre esta lista.
        private List<VentaReporteDTO> _ventas = new List<VentaReporteDTO>();

        public FrmConsultaVentas()
        {
            Estilo.Formulario(this); Estilo.Grid(gridVentas); Estilo.Grid(gridDetalle);

            var bLimpiar = Estilo.Boton("Limpiar", false);
            


            txtCliente.TextChanged += (s, e) => Filtrar();
            dtpDesde.ValueChanged += (s, e) => Filtrar();
            dtpHasta.ValueChanged += (s, e) => Filtrar();
            bLimpiar.Click += (s, e) => LimpiarFiltros();
            gridVentas.SelectionChanged += (s, e) => MostrarDetalle();




            var filtros = Estilo.Fila(
                Estilo.Campo("Cliente", txtCliente, 220), Estilo.Campo("Desde", dtpDesde, 130),
                Estilo.Campo("Hasta", dtpHasta, 130), Estilo.Campo(" ", bLimpiar), Estilo.Campo("Resumen", lblResumen));


            // Estilo.Raiz solo deja que una fila ocupe todo el espacio sobrante. Estilo.Raiz usa la misma idea.
            var tablas = new TableLayoutPanel { ColumnCount = 1, RowCount = 3, Margin = new Padding(0) };
            tablas.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tablas.RowStyles.Add(new RowStyle(SizeType.Percent, 55F));
            tablas.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tablas.RowStyles.Add(new RowStyle(SizeType.Percent, 45F));
            tablas.Controls.Add(gridVentas, 0, 0);
            tablas.Controls.Add(new Label { Text = "Detalle de la venta seleccionada", AutoSize = true, ForeColor = Estilo.TextoSuave, Margin = new Padding(0, 10, 0, 4) }, 0, 1);
            tablas.Controls.Add(gridDetalle, 0, 2);

           
            Estilo.Raiz(this, "Consulta de ventas", tablas, filtros, tablas);

            Load += (s, e) => Cargar();
        }

        // llama todas las ventas de la base y aplica los filtros.
        private void Cargar()
        {
            try
            {
                _ventas = new VentaService().Reporte();
                Filtrar();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // la lista en memoria con LINQ 
        private void Filtrar()
        {
            string texto = txtCliente.Text.Trim().ToUpper();
            List<VentaReporteDTO> filtradas = _ventas.Where(v => v.Cliente.ToUpper().Contains(texto)).ToList();

            if (dtpDesde.Checked)
            {
                filtradas = filtradas.Where(v => v.Fecha.Date >= dtpDesde.Value.Date).ToList();
            }

            if (dtpHasta.Checked)
            {
                filtradas = filtradas.Where(v => v.Fecha.Date <= dtpHasta.Value.Date).ToList();
            }

            gridVentas.DataSource = filtradas;
            lblResumen.Text = $"{filtradas.Count} ventas · Total {filtradas.Sum(v => v.Total):C2}";
        }

        private void LimpiarFiltros()
        {
            txtCliente.Clear();
            dtpDesde.Checked = false;
            dtpHasta.Checked = false;
            Filtrar();
        }

        // Muestra el detalle de la venta seleccionada 
        private void MostrarDetalle()
        {

            VentaReporteDTO? venta = gridVentas.CurrentRow?.DataBoundItem as VentaReporteDTO;
            if (venta == null)
            {
                gridDetalle.DataSource = null;
                return;
            }

            try
            {
                gridDetalle.DataSource = new VentaService().ObtenerDetalle(venta.Id);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
