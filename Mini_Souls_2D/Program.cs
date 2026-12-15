using System;
using System.Linq;
using System.Windows.Forms;
using Mini_Souls_2D.Datos;
using Mini_Souls_2D.principal;

namespace Mini_Souls_2D;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        InstanciaLocalMariaDb instancia = null;
        if (args.Contains("--mariadb") && string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("MINISOULS_MARIADB")))
        {
            try
            {
                instancia = InstanciaLocalMariaDb.Iniciar();
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("No se pudo iniciar MariaDB. " + ex.Message);
                return 1;
            }
        }
        using var servidor = instancia;
        using var juego = new Game1();
        juego.Run();
        return 0;
    }
}
