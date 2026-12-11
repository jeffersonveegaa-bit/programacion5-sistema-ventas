using System;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;
using Negocio;
using System.Collections.Generic;
using Entidades;

namespace Presentacion
{
    public class FrmDashboard : Form
    {
        private readonly Chart grafico = new() { Dock = DockStyle.Fill };
        private readonly List<VentaReporteDTO> _ventas;

        public FrmDashboard(List<VentaReporteDTO> ventas)
        {
            _ventas = ventas;
            Text = "Dashboard";
            Width = 900;
            Height = 550;
            Controls.Add(grafico);
            Load += (_, _) => CargarGrafico();
        }

        private void CargarGrafico()
        {
            grafico.ChartAreas.Clear();
            grafico.Series.Clear();
            grafico.Titles.Clear();
            grafico.Legends.Clear();

            var area = new ChartArea("Principal");
            area.AxisX.LabelStyle.Format = "dd/MM/yyyy";
            area.AxisY.Title = "Total vendido";
            grafico.ChartAreas.Add(area);
            grafico.Titles.Add(_ventas.Count == 0 ? "No hay ventas en el rango seleccionado" : "Total de ventas por día");

            var serie = new Series("Ventas") { ChartType = SeriesChartType.Column, XValueType = ChartValueType.Date };
            foreach (var (fecha, total) in VentaService.TotalPorDia(_ventas))
                serie.Points.AddXY(fecha, (double)total);
            grafico.Series.Add(serie);
        }
    }
}