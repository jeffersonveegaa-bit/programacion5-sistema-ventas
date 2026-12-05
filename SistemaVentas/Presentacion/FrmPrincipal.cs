using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Presentacion
{
    // <summary>Ventana principal con menú lateral.</summary>
    public class FrmPrincipal : Form
    {
        private readonly Panel contenido = new() { Dock = DockStyle.Fill, Padding = new Padding(24) };
        private readonly List<Button> _botones = new();

        //<summary>implementacion modo oscuro</summary>
        private FlowLayoutPanel _menu = null!;
        private Func<Form> _actual = () => new FrmProductos();
        private Button _activo = null!;
        private Button _bModo = null!;


        public FrmPrincipal()
        {
            Text = "Sistema de Ventas"; WindowState = FormWindowState.Maximized; MinimumSize = new Size(820, 520);
            Estilo.Formulario(this);

            var menu = new FlowLayoutPanel
            {
                Dock = DockStyle.Left,
                Width = 220,
                BackColor = Estilo.Superficie, //modo ocuro, remplazo de linea, BackColor = Color.White,

                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(12)
            };
            _menu = menu;  // se agrega variable _menu para aplicar apariencia modo oscuro
            menu.Controls.Add(new Label { Text = "Sistema de Ventas", Font = new Font("Segoe UI Semibold", 12F), AutoSize = true, Margin = new Padding(4, 8, 4, 20) });
            Agregar(menu, "Productos", () => new FrmProductos());
            Agregar(menu, "Clientes", () => new FrmClientes());
            Agregar(menu, "Nueva venta", () => new FrmVentas());
            Agregar(menu, "Consultar ventas", () => new FrmConsultaVentas());
            Agregar(menu, "Reportes", () => new FrmReportes());

            // <summary> boton para salir del programa.</summary>
            var bSalir = Estilo.BotonPeligro("Salir del sistema"); 
            bSalir.BackColor = Color.FromArgb(185, 28, 28);
            bSalir.ForeColor = Color.White;
            bSalir.AutoSize = false; bSalir.Size = new Size(190, 40); bSalir.Margin = new Padding(0, 20, 0, 0);
            bSalir.TextAlign = ContentAlignment.MiddleLeft;
            bSalir.Click += (_, _) => Close();
            menu.Controls.Add(bSalir);

            //<summary> boton modo oscuro </summary>
            var bModo = Estilo.Boton("☾  Modo oscuro", false);
            bModo.AutoSize = false;
            bModo.Size = new Size(190, 40);
            bModo.Margin = new Padding(0, 250, 0, 0);
            bModo.TextAlign = ContentAlignment.MiddleCenter;
            bModo.Font = new Font(bModo.Font, FontStyle.Bold);
            bModo.FlatAppearance.BorderSize = 1;
            bModo.Click += (_, _) =>
            {
                AplicarModo(!Estilo.Oscuro);
                bModo.Text = Estilo.Oscuro ? "☀  Modo claro" : "☾  Modo oscuro";
            };
            _bModo = bModo;
            ActualizarBotonModo();
            menu.Controls.Add(bModo); _botones.Add(bModo);


            Controls.Add(contenido); Controls.Add(menu);
            Marcar(_botones[0]);
            Abrir(new FrmProductos());
        }

        private void Agregar(FlowLayoutPanel menu, string texto, Func<Form> crear)
        {
            var b = Estilo.Boton(texto, false);
            b.AutoSize = false; b.Size = new Size(190, 40); b.Margin = new Padding(0, 0, 0, 6);
            b.TextAlign = ContentAlignment.MiddleLeft; b.FlatAppearance.BorderSize = 0;
            b.Click += (_, _) => { Marcar(b); _actual = crear; Abrir(crear()); }; // se agrega instrucccion  _actual = crear; para mntener el modo oscuro/claro
            menu.Controls.Add(b); _botones.Add(b);
        }


        // <summary> metodo marcar, controla la aprarincia de la pantalla que esté abierta.</summary>
        private void Marcar(Button activo) 
        {
            _activo = activo;
            foreach (var b in _botones) { b.BackColor = b == activo ? Estilo.Seleccion : Estilo.Superficie; b.ForeColor = Estilo.Texto; }
        }

        /// <summary> Ajusta el borde y el color al pasar el mouse encima </summary>
        private void ActualizarBotonModo()
        {
            _bModo.FlatAppearance.BorderColor = Estilo.Primario;
            _bModo.FlatAppearance.MouseOverBackColor = Estilo.Seleccion;
        }

        /// <summary> este método es el encargado de coordinar el cambio entre modo claro y oscuro </summary>
        private void AplicarModo(bool oscuro) //
        {
            Estilo.CambiarModo(oscuro);
            BackColor = Estilo.Fondo; ForeColor = Estilo.Texto;
            _menu.BackColor = Estilo.Superficie;
            Marcar(_activo);
            ActualizarBotonModo();
            Abrir(_actual());
        }


        /// <summary>Muestra el formulario dentro del panel principal.</summary>
        private void Abrir(Form f)
         {
             var anteriores = new Control[contenido.Controls.Count];
             contenido.Controls.CopyTo(anteriores, 0);
             contenido.Controls.Clear();
             foreach (var anterior in anteriores) anterior.Dispose();
             f.TopLevel = false; f.FormBorderStyle = FormBorderStyle.None; f.Dock = DockStyle.Fill;
             contenido.Controls.Add(f); f.Show();
         }

    }
}