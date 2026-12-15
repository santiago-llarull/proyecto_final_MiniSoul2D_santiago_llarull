using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using MySqlConnector;

namespace Mini_Souls_2D.Datos;

internal class InstanciaLocalMariaDb : IDisposable
{
    private const string Version = "11.4.14";
    private const string Paquete = "mariadb-" + Version + "-winx64";
    private const string Huella = "9D9B410EB7B65F6616F29D933D76EE90CF7AF4BA179A2D437E0F09F5BF6650DF";
    private const uint Puerto = 33127;
    private static readonly string[] Usuarios =
        { "ms2_juego", "ms2_demo", "ms2_analista", "ms2_informes", "ms2_operador", "ms2_soporte", "ms2_auditor" };
    private static readonly string[] Scripts =
        { "01_esquema", "02_relaciones_y_disparadores", "03_consultas", "04_procedimientos", "05_roles" };
    private readonly string carpeta;
    private readonly FileStream bloqueo;
    private string bin, opcionesAdministrador;
    private Process servidor;

    private InstanciaLocalMariaDb(string carpeta)
    {
        this.carpeta = carpeta;
        Directory.CreateDirectory(carpeta);
        bloqueo = File.Open(Path.Combine(carpeta, "arranque.lock"), FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
    }

    public static InstanciaLocalMariaDb Iniciar()
    {
        string carpeta = Environment.GetEnvironmentVariable("MINISOULS_CARPETA_MARIADB")
            ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Mini Souls 2D", "MariaDB");
        var instancia = new InstanciaLocalMariaDb(Path.GetFullPath(carpeta));
        try
        {
            instancia.Preparar();
            return instancia;
        }
        catch
        {
            instancia.Dispose();
            throw;
        }
    }

    private void Preparar()
    {
        bin = Environment.GetEnvironmentVariable("MINISOULS_BIN_MARIADB") ?? ObtenerBinarios();
        bin = Path.GetFullPath(bin);
        string datos = Path.Combine(carpeta, "datos");
        string archivo = Path.Combine(carpeta, "cuentas-locales.json");
        var claves = LeerClaves(archivo);
        if (!Directory.Exists(Path.Combine(datos, "mysql")))
        {
            Comando("mariadb-install-db.exe", new[] { $"--datadir={datos}", $"--password={claves["root"]}", $"--port={Puerto}" });
        }

        opcionesAdministrador = Path.Combine(carpeta, "administrador.ini");
        File.WriteAllText(opcionesAdministrador,
            $"[client]\nhost=127.0.0.1\nport={Puerto}\nuser=root\npassword={claves["root"]}\n", Encoding.ASCII);

        var opciones = IniciarProceso("mariadbd.exe", new[]
        {
            "--no-defaults", $"--basedir={Directory.GetParent(bin).FullName}", $"--datadir={datos}",
            $"--port={Puerto}", "--bind-address=127.0.0.1", $"--log-error={Path.Combine(carpeta, "servidor.log")}"
        });
        servidor = Process.Start(opciones) ?? throw new IOException("No se pudo iniciar MariaDB.");

        var limite = Stopwatch.StartNew();
        while (!IntentarComando("mariadb.exe", new[] { $"--defaults-file={opcionesAdministrador}", "--connect-timeout=1", "--execute=SELECT 1" }))
        {
            if (servidor.HasExited || limite.Elapsed.TotalSeconds > 18)
                throw new IOException("MariaDB no inició. Revisá el puerto local 33127 e intentá de nuevo.");
            Thread.Sleep(250);
        }
        if (servidor.HasExited)
            throw new IOException("MariaDB cerró durante el arranque.");

        AplicarEsquema(claves);
        Environment.SetEnvironmentVariable("MINISOULS_MARIADB", new MySqlConnectionStringBuilder
        {
            Server = "127.0.0.1", Port = Puerto, UserID = "ms2_juego", Password = claves["ms2_juego"], Database = "mini_souls_2d"
        }.ConnectionString);
        Console.WriteLine("MariaDB disponible en 127.0.0.1:" + Puerto);
    }

    private string ObtenerBinarios()
    {
        string destino = Path.Combine(carpeta, Paquete);
        if (File.Exists(Path.Combine(destino, "bin", "mariadbd.exe")))
            return Path.Combine(destino, "bin");

        Console.WriteLine("Descargando MariaDB oficial para el primer arranque...");
        string temporal = Path.Combine(carpeta, "descarga-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temporal);
        try
        {
            string zip = Path.Combine(temporal, Paquete + ".zip");
            var uri = $"https://archive.mariadb.org/mariadb-{Version}/winx64-packages/{Paquete}.zip";
            var descarga = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "curl.exe"))
            {
                UseShellExecute = false,
                CreateNoWindow = true
            };
            foreach (var arg in new[] { "--fail", "--location", "--retry", "1", "--connect-timeout", "12",
                         "--max-time", "120", "--silent", "--show-error", "--output", zip, uri })
                descarga.ArgumentList.Add(arg);
            Ejecutar(descarga, null, 145000);

            using (Stream archivo = File.OpenRead(zip))
                if (Convert.ToHexString(SHA256.HashData(archivo)) != Huella)
                    throw new IOException("La descarga de MariaDB no coincide con la huella esperada.");

            ZipFile.ExtractToDirectory(zip, temporal);
            Directory.Move(Path.Combine(temporal, Paquete), destino);
            return Path.Combine(destino, "bin");
        }
        finally
        {
            Directory.Delete(temporal, recursive: true);
        }
    }

    private static Dictionary<string, string> LeerClaves(string archivo)
    {
        if (File.Exists(archivo))
            return JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(archivo));
        var claves = new Dictionary<string, string>();
        claves["root"] = CrearClave();
        foreach (string usuario in Usuarios)
            claves[usuario] = CrearClave();
        File.WriteAllText(archivo, JsonSerializer.Serialize(claves, new JsonSerializerOptions { WriteIndented = true }));
        return claves;
    }

    private static string CrearClave()
    {
        return "Ms2-Aa7-" + Convert.ToHexString(RandomNumberGenerator.GetBytes(18)) + "!";
    }

    private void AplicarEsquema(Dictionary<string, string> claves)
    {
        var sql = new List<string>();
        foreach (string nombre in Scripts)
        {
            string archivo = Path.Combine(AppContext.BaseDirectory, "Base de datos", nombre + ".sql");
            sql.Add(File.ReadAllText(archivo));
        }
        string marca = Path.Combine(carpeta, "esquema.sha256");
        string hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join("\n", sql))));
        if (File.Exists(marca) && File.ReadAllText(marca) == hash)
            return;
        sql[^1] = Regex.Replace(sql[^1], "(CREATE USER IF NOT EXISTS '([^']+)'@'localhost' IDENTIFIED BY ')[^']+",
            m => m.Groups[1].Value + claves[m.Groups[2].Value]);
        foreach (string bloque in sql)
            Comando("mariadb.exe", new[] { $"--defaults-file={opcionesAdministrador}", "--default-character-set=utf8mb4", "--batch" }, bloque);
        File.WriteAllText(marca, hash);
    }

    private ProcessStartInfo IniciarProceso(string nombre, string[] argumentos)
    {
        var info = new ProcessStartInfo(Path.Combine(bin, nombre)) { UseShellExecute = false, CreateNoWindow = true };
        foreach (string argumento in argumentos)
            info.ArgumentList.Add(argumento);
        return info;
    }

    private bool IntentarComando(string nombre, string[] argumentos)
    {
        try { Comando(nombre, argumentos); return true; }
        catch (IOException) { return false; }
    }

    private void Comando(string nombre, string[] argumentos, string entrada = null)
    {
        var info = IniciarProceso(nombre, argumentos);
        Ejecutar(info, entrada, 40000);
    }

    private static void Ejecutar(ProcessStartInfo info, string entrada, int esperaMs)
    {
        string nombre = Path.GetFileName(info.FileName);
        info.RedirectStandardInput = entrada != null;
        info.RedirectStandardOutput = info.RedirectStandardError = true;
        info.StandardOutputEncoding = info.StandardErrorEncoding = Encoding.UTF8;
        if (entrada != null)
            info.StandardInputEncoding = new UTF8Encoding(false);
        using var proc = Process.Start(info) ?? throw new IOException("No se pudo abrir " + nombre);
        var salida = proc.StandardOutput.ReadToEndAsync();
        var errores = proc.StandardError.ReadToEndAsync();
        if (entrada != null)
        {
            proc.StandardInput.Write(entrada);
            proc.StandardInput.Close();
        }

        if (!proc.WaitForExit(esperaMs))
        {
            proc.Kill();
            throw new IOException(nombre + " no terminó a tiempo.");
        }
        if (proc.ExitCode != 0)
            throw new IOException(nombre + " devolvió el código " + proc.ExitCode + ".");
        _ = salida.GetAwaiter().GetResult();
        _ = errores.GetAwaiter().GetResult();
    }

    public void Dispose()
    {
        try
        {
            if (servidor != null && !servidor.HasExited)
            {
                IntentarComando("mariadb-admin.exe", new[] { $"--defaults-file={opcionesAdministrador}", "--connect-timeout=1", "shutdown" });
                if (!servidor.WaitForExit(7000))
                    servidor.Kill();
            }
        }
        finally
        {
            servidor?.Dispose();
            bloqueo.Dispose();
        }
    }
}
