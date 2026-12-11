using Entidades;
using Microsoft.VisualBasic;
using Negocio;
using System;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;

namespace Presentacion
{
    /// <summary> Reportes de ventas, productos y clientes con exportación. </summary>
    public class FrmReportes : Form
    {
        private readonly ComboBox cboTipo = new() { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly DataGridView grid = new();
        private readonly Label lblResumen = new() { AutoSize = true, Margin = new Padding(0, 6, 0, 0) };

        private readonly Button bVolver =
            Estilo.Boton("Volver a ventas", false);
        private readonly DateTimePicker dtDesde =
            new() { Value = DateTime.Today };

        private readonly DateTimePicker dtHasta =
            new() { Value = DateTime.Today };

        private bool _mostrandoDetalle = false;
        private List<VentaReporteDTO> _ventasMostradas = new(); //Lista solo para lo mostrado en pantalla
        private int _ventaSeleccionada = 0;
        private string _clienteSeleccionado = "";
        public FrmReportes()
        {
            Estilo.Formulario(this); Estilo.Grid(grid);
            grid.CellClick += MostrarDetalleVenta;
            cboTipo.Items.AddRange(new object[] { "Ventas", "Productos", "Clientes", "Productos bajo stock", "Detalle de venta" });
            cboTipo.SelectedIndexChanged += (_, _) =>
            {

                if (!_mostrandoDetalle)
                {
                    bVolver.Visible = false;
                }

                ActualizarControlesFiltro();

                _mostrandoDetalle = false;

                Cargar();
            };
            var bExcel = Estilo.Boton("Exportar Excel", false);
            bExcel.Click += ExportarExcel;
            var bPdf = Estilo.Boton("Exportar PDF", false);
            bPdf.Click += ExportarPdf;
            var bFiltrar = Estilo.Boton("Filtrar", false);
            bFiltrar.Click += (_, _) =>
            {
                _mostrandoDetalle = false;
                Cargar();
            };
            var bGrafico = Estilo.Boton("Gráfico de ventas", false);
            
            bVolver.Click += (_, _) =>
            {
                _mostrandoDetalle = false;
                _ventaSeleccionada = 0;

                bVolver.Visible = false;

                cboTipo.SelectedIndex = 0;
                Cargar();
            };
            bGrafico.Click += (_, _) => { using var dashboard = new FrmDashboard(_ventasMostradas); dashboard.ShowDialog(); };
            var barra = Estilo.Fila(
                Estilo.Campo("Tipo de reporte", cboTipo, 240),
                Estilo.Campo("Desde", dtDesde, 120),
                Estilo.Campo("Hasta", dtHasta, 120),
                Estilo.Campo(" ", bFiltrar),
                Estilo.Campo(" ", bExcel),
                Estilo.Campo(" ", bPdf),
                Estilo.Campo(" ", bGrafico),
                Estilo.Campo(" ", bVolver),
                Estilo.Campo("Resumen", lblResumen));
            Estilo.Raiz(this, "Reportes", grid, barra, grid);
            Load += (_, _) => cboTipo.SelectedIndex = 0;

        }

        private void ActualizarControlesFiltro()
        {
            bool mostrarFechas = cboTipo.SelectedIndex == 0;

            dtDesde.Visible = mostrarFechas;
            dtHasta.Visible = mostrarFechas;
        }

        private void Cargar()
        {
            ActualizarControlesFiltro();
            try
            {
                switch (cboTipo.SelectedIndex)
                {
                    case 0:
                        _ventasMostradas = new VentaService().Reporte(dtDesde.Value, dtHasta.Value);
                        grid.DataSource = _ventasMostradas;
                        lblResumen.Text = $"{_ventasMostradas.Count} ventas · Total {_ventasMostradas.Sum(x => x.Total):C2}";
                    break;

                    case 1: grid.DataSource = new ProductoService().Listar(); lblResumen.Text = ""; break;
                    case 2: grid.DataSource = new ClienteService().Listar(); lblResumen.Text = ""; break;
                    case 3: grid.DataSource = new ProductoService().BajoStock(); lblResumen.Text = "";
                    break;
                }
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Error"); }
        }

        /// <summary> Método para cargar detalles en el clic de ventas </summary>
        private void MostrarDetalleVenta(object? sender, DataGridViewCellEventArgs e)
        {
            if (cboTipo.SelectedIndex != 0)
                return;

            if (e.RowIndex < 0)
                return;

            if (grid.Rows[e.RowIndex].DataBoundItem is not VentaReporteDTO venta)
                return;

            _mostrandoDetalle = true;
            _ventaSeleccionada = venta.Id;
            _clienteSeleccionado = venta.Cliente;

            bVolver.Visible = true;

            var detalle = new VentaService().ObtenerDetalle(venta.Id);

            grid.DataSource = detalle;

            lblResumen.Text =
                lblResumen.Text = $"Detalle de la venta #{venta.Id} · {venta.Cliente}";
        }

        /// <summary> Método para exportar el reporte en Excel </summary>
        private void ExportarExcel(object? s, EventArgs e)
        {
            string nombreArchivo = _mostrandoDetalle
            ? $"detalleVentas_{_ventaSeleccionada}.xlsx"
            : $"reporte_{cboTipo.Text}.xlsx";

            using var dlg = new SaveFileDialog
            {
                Filter = "Excel|*.xlsx",
                FileName = nombreArchivo
            };
            if (dlg.ShowDialog() != DialogResult.OK) return;
            try
            {
                switch (cboTipo.SelectedIndex)
                {
                    case 0:

                        if (_mostrandoDetalle)
                        {
                            Exportador.AExcel(
                                new VentaService().ObtenerDetalle(_ventaSeleccionada),
                                dlg.FileName,
                                $"Detalle de venta #{_ventaSeleccionada} - {_clienteSeleccionado}");
                        }
                        else
                        {
                            Exportador.AExcel(
                                _ventasMostradas,
                                dlg.FileName);
                        }

                        break;
                    case 1: Exportador.AExcel(new ProductoService().Listar(), dlg.FileName); break;
                    case 2: Exportador.AExcel(new ClienteService().Listar(), dlg.FileName); break;
                    case 3: Exportador.AExcel(new ProductoService().BajoStock(), dlg.FileName); break;
                }
                MessageBox.Show("Reporte exportado.", "Reportes");
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        /// <summary> Método para exportar reporte en PDF </summary>
        private void ExportarPdf(object? s, EventArgs e)
        {
            string nombreArchivo = _mostrandoDetalle
            ? $"detalleVentas_{_ventaSeleccionada}.pdf"
            : $"reporte_{cboTipo.Text}.pdf";

            using var dlg = new SaveFileDialog
            {
                Filter = "PDF|*.pdf",
                FileName = nombreArchivo
            };
            if (dlg.ShowDialog() != DialogResult.OK) return;
            try
            {
                switch (cboTipo.SelectedIndex)
                {
                    case 0:

                        if (_mostrandoDetalle)
                        {
                            Exportador.APdf(
                                new VentaService().ObtenerDetalle(_ventaSeleccionada),
                                dlg.FileName,
                                $"Detalle de venta #{_ventaSeleccionada} - {_clienteSeleccionado}");
                        }
                        else
                        {
                            Exportador.APdf(
                                _ventasMostradas,
                                dlg.FileName,
                                "Reporte de ventas");
                        }

                        break;
                    case 1: Exportador.APdf(new ProductoService().Listar(), dlg.FileName, "Reporte de productos"); break;
                    case 2: Exportador.APdf(new ClienteService().Listar(), dlg.FileName, "Reporte de clientes"); break;
                    case 3: Exportador.APdf(new ProductoService().BajoStock(), dlg.FileName, "Productos bajo stock"); break;
                }
                MessageBox.Show("Reporte exportado.", "Reportes");
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }
    }
}