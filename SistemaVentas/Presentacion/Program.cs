
using System;
using System.Windows.Forms;

namespace Presentacion
{
   // Punto de entrada: aquí empieza a ejecutarse el programa.
    internal static class Program
    {   // Indica que la ventana trabaja en un solo hilo, requisito de Windows Forms.
        [STAThread]
        // Main es el método que se ejecuta primero al abrir el programa
        static void Main()
        {    // Prepara la configuración básica de las ventanas como la fuente, estilos...
            ApplicationConfiguration.Initialize();
            
            using var login = new FrmLogin();

            
         
       
           
            if (login.ShowDialog() == DialogResult.OK) Application.Run(new FrmPrincipal());  //  mantiene el programa funcionando hasta que el usuario la cierre.
        }
    }
}
