using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Microsoft.Data.Sqlite;

namespace Mini_Souls_2D.Datos;

public class HistorialPartidas : IHistorialPartidas
{
    private string ruta;
    public string Origen
    {
        get { return "SQLite local"; }
    }

    static HistorialPartidas()
    {
        SQLitePCL.raw.SetProvider(new SQLitePCL.SQLite3Provider_winsqlite3());
    }

    public HistorialPartidas() { }

    public HistorialPartidas(string ruta)
    {
        this.ruta = Path.GetFullPath(ruta);
    }

    private static string ElegirRuta()
    {
        const string archivo = "partidas.sqlite";
        string portatil = Path.Combine(AppContext.BaseDirectory, archivo);
        string respaldo = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Mini Souls 2D", archivo);
        if (File.Exists(portatil))
            return portatil;
        if (File.Exists(respaldo))
            return respaldo;

        try
        {
            using var nuevo = File.Open(portatil, FileMode.CreateNew, FileAccess.Write, FileShare.ReadWrite);
            return portatil;
        }
        catch (UnauthorizedAccessException)
        {
            return respaldo;
        }
        catch (IOException ex) when ((ex.HResult & 0xffff) == 19)
        {
            return respaldo;
        }
        catch (IOException) when (File.Exists(portatil))
        {
            return portatil;
        }
    }

    private SqliteConnection Abrir()
    {
        if (ruta == null)
            ruta = ElegirRuta();
        Directory.CreateDirectory(Path.GetDirectoryName(ruta));
        var opciones = new SqliteConnectionStringBuilder
        {
            DataSource = ruta,
            Pooling = false,
            DefaultTimeout = 2
        };
        var conexion = new SqliteConnection(opciones.ToString());
        try
        {
            conexion.Open();
            PrepararTablas(conexion);
            return conexion;
        }
        catch
        {
            conexion.Dispose();
            throw;
        }
    }

    private static void PrepararTablas(SqliteConnection conexion)
    {
        using var transaccion = conexion.BeginTransaction();
        using var comando = conexion.CreateCommand();
        comando.Transaction = transaccion;

        string archivo = Path.Combine(AppContext.BaseDirectory, "Base de datos", "SQLite", "esquema.sql");
        comando.CommandText = File.ReadAllText(archivo);
        comando.ExecuteNonQuery();

        comando.CommandText = "SELECT COUNT(*) FROM pragma_table_info('HistorialPartidas') WHERE name = 'clase';";
        bool faltaClase = (long)comando.ExecuteScalar() == 0;
        if (faltaClase)
        {
            comando.CommandText = "ALTER TABLE HistorialPartidas ADD COLUMN clase TEXT CHECK (clase IN ('caballero', 'mago'));";
            comando.ExecuteNonQuery();
        }
        transaccion.Commit();
    }

    public void Guardar(Partida partida)
    {
        using var conexion = Abrir();
        using var comando = conexion.CreateCommand();
        comando.CommandText = """
            INSERT INTO HistorialPartidas (id, fecha, resultado, tiempo_combate, danio_causado,
                 danio_recibido, cantidad_ataques, cantidad_bloqueos, cantidad_evasiones, clase)
            VALUES ($id, $fecha, $resultado, $tiempo, $causado, $recibido, $ataques, $bloqueos, $evasiones, $clase)
            ON CONFLICT(id) DO NOTHING;
            """;
        comando.Parameters.AddWithValue("$id", partida.Id.ToString("D"));
        comando.Parameters.AddWithValue("$fecha", partida.Fecha.UtcDateTime.ToString("O", CultureInfo.InvariantCulture));
        comando.Parameters.AddWithValue("$resultado", partida.Victoria ? "Victoria" : "Derrota");
        comando.Parameters.AddWithValue("$tiempo", partida.TiempoCombate.TotalSeconds);
        comando.Parameters.AddWithValue("$causado", partida.DanioCausado);
        comando.Parameters.AddWithValue("$recibido", partida.DanioRecibido);
        comando.Parameters.AddWithValue("$ataques", partida.Ataques);
        comando.Parameters.AddWithValue("$bloqueos", partida.Bloqueos);
        comando.Parameters.AddWithValue("$evasiones", partida.Evasiones);
        comando.Parameters.AddWithValue("$clase", (object)partida.Clase ?? DBNull.Value);
        comando.ExecuteNonQuery();
    }

    public EstadisticasGlobales ObtenerEstadisticas()
    {
        using var conexion = Abrir();
        using var comando = conexion.CreateCommand();
        comando.CommandText = "SELECT intentos, victorias, derrotas, mejor_tiempo FROM EstadisticasGlobales WHERE id = 1;";
        using var lector = comando.ExecuteReader();
        lector.Read();
        TimeSpan? mejorTiempo = null;
        if (lector["mejor_tiempo"] != DBNull.Value)
            mejorTiempo = TimeSpan.FromSeconds(Convert.ToDouble(lector["mejor_tiempo"]));

        return new EstadisticasGlobales(
            Convert.ToInt32(lector["intentos"]),
            Convert.ToInt32(lector["victorias"]),
            Convert.ToInt32(lector["derrotas"]),
            mejorTiempo);
    }

    public IReadOnlyList<Partida> ObtenerHistorial(int limite = 10)
    {
        if (limite < 0)
            throw new ArgumentOutOfRangeException(nameof(limite));
        using var conexion = Abrir();
        using var comando = conexion.CreateCommand();
        comando.CommandText = """
            SELECT id, fecha, resultado, tiempo_combate, danio_causado, danio_recibido,
                cantidad_ataques, cantidad_bloqueos, cantidad_evasiones, clase
            FROM HistorialPartidas ORDER BY fecha DESC, rowid DESC LIMIT $limite;
            """;
        comando.Parameters.AddWithValue("$limite", limite);
        using var lector = comando.ExecuteReader();
        var partidas = new List<Partida>();
        while (lector.Read())
        {
            string fechaGuardada = (string)lector["fecha"];
            DateTimeOffset fecha = DateTimeOffset.Parse(fechaGuardada, CultureInfo.InvariantCulture);
            var partida = new Partida(
                id: Guid.Parse((string)lector["id"]),
                fecha: fecha.ToLocalTime(),
                victoria: (string)lector["resultado"] == "Victoria",
                tiempoCombate: TimeSpan.FromSeconds(Convert.ToDouble(lector["tiempo_combate"])),
                danioCausado: Convert.ToInt32(lector["danio_causado"]),
                danioRecibido: Convert.ToInt32(lector["danio_recibido"]),
                ataques: Convert.ToInt32(lector["cantidad_ataques"]),
                bloqueos: Convert.ToInt32(lector["cantidad_bloqueos"]),
                evasiones: Convert.ToInt32(lector["cantidad_evasiones"]),
                clase: lector["clase"] as string);
            partidas.Add(partida);
        }
        return partidas;
    }
}
