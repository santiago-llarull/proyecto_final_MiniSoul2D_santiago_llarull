using System;
using System.Collections.Generic;
using MySqlConnector;

namespace Mini_Souls_2D.Datos;

public class HistorialMariaDb : IHistorialPartidas
{
    private readonly string conexion;
    private readonly string perfil;
    public string Origen
    {
        get { return "MariaDB"; }
    }

    public HistorialMariaDb(string conexion, string perfil)
    {
        this.conexion = conexion;
        this.perfil = perfil;
    }

    public static IHistorialPartidas DesdeEntorno()
    {
        string conexion = Environment.GetEnvironmentVariable("MINISOULS_MARIADB");
        if (string.IsNullOrWhiteSpace(conexion))
            return new HistorialPartidas();

        string perfil = Environment.GetEnvironmentVariable("MINISOULS_PERFIL")?.Trim();
        if (string.IsNullOrEmpty(perfil))
            perfil = "Local";
        return new HistorialMariaDb(conexion, perfil);
    }

    private MySqlConnection Abrir()
    {
        if (perfil.Length > 32 || perfil.IndexOfAny(new[] { '\r', '\n', '\t' }) >= 0)
            throw new ArgumentException("El perfil debe tener hasta 32 caracteres en una sola línea.");

        var opciones = new MySqlConnectionStringBuilder(conexion)
        {
            Database = "mini_souls_2d",
            GuidFormat = MySqlGuidFormat.Char36,
            ConnectionTimeout = 2,
            DefaultCommandTimeout = 3
        };
        var db = new MySqlConnection(opciones.ConnectionString);
        try
        {
            db.Open();
            return db;
        }
        catch
        {
            db.Dispose();
            throw;
        }
    }

    public void Guardar(Partida partida)
    {
        using var db = Abrir();
        using var comando = db.CreateCommand();
        comando.CommandText = """
            CALL sp_registrar_partida(@id, @perfil, @clase, 'ceniza', @fin, @resultado, @ms,
                @causado, @recibido, @ataques, @bloqueos, @evasiones);
            """;
        comando.Parameters.AddWithValue("@id", partida.Id.ToString("D"));
        comando.Parameters.AddWithValue("@perfil", perfil);
        comando.Parameters.AddWithValue("@clase", partida.Clase ?? "caballero");
        long milisegundos = partida.Fecha.ToUnixTimeMilliseconds();
        DateTime finUtc = DateTimeOffset.FromUnixTimeMilliseconds(milisegundos).UtcDateTime;
        comando.Parameters.AddWithValue("@fin", finUtc);
        comando.Parameters.AddWithValue("@resultado", partida.Victoria ? "victoria" : "derrota");
        comando.Parameters.AddWithValue("@ms", (uint)Math.Clamp(partida.TiempoCombate.TotalMilliseconds, 1, uint.MaxValue));
        comando.Parameters.AddWithValue("@causado", partida.DanioCausado);
        comando.Parameters.AddWithValue("@recibido", partida.DanioRecibido);
        comando.Parameters.AddWithValue("@ataques", partida.Ataques);
        comando.Parameters.AddWithValue("@bloqueos", partida.Bloqueos);
        comando.Parameters.AddWithValue("@evasiones", partida.Evasiones);
        comando.ExecuteNonQuery();
    }

    public EstadisticasGlobales ObtenerEstadisticas()
    {
        using var db = Abrir();
        using var comando = db.CreateCommand();
        comando.CommandText = """
            SELECT intentos, victorias, derrotas, mejor_ms FROM v_resumen_jugador
            WHERE alias = CONVERT(@perfil USING utf8mb4) COLLATE utf8mb4_unicode_ci;
            """;
        comando.Parameters.AddWithValue("@perfil", perfil);
        using var lector = comando.ExecuteReader();
        if (!lector.Read())
            return new EstadisticasGlobales(0, 0, 0, null);
        TimeSpan? mejorTiempo = null;
        if (lector["mejor_ms"] != DBNull.Value)
            mejorTiempo = TimeSpan.FromMilliseconds(lector.GetUInt32("mejor_ms"));

        return new EstadisticasGlobales(
            Contador(lector, "intentos"),
            Contador(lector, "victorias"),
            Contador(lector, "derrotas"),
            mejorTiempo);
    }

    public IReadOnlyList<Partida> ObtenerHistorial(int limite = 10)
    {
        using var db = Abrir();
        using var comando = db.CreateCommand();
        comando.CommandText = "CALL sp_listar_partidas(@perfil, @limite);";
        comando.Parameters.AddWithValue("@perfil", perfil);
        comando.Parameters.AddWithValue("@limite", limite);
        using var lector = comando.ExecuteReader();
        var partidas = new List<Partida>();
        while (lector.Read())
        {
            DateTime fecha = DateTime.SpecifyKind(lector.GetDateTime("fin_utc"), DateTimeKind.Utc);
            var partida = new Partida(
                id: lector.GetGuid("id"),
                fecha: fecha,
                victoria: lector.GetString("resultado") == "victoria",
                tiempoCombate: TimeSpan.FromMilliseconds(lector.GetUInt32("duracion_ms")),
                danioCausado: Contador(lector, "danio_causado"),
                danioRecibido: Contador(lector, "danio_recibido"),
                ataques: Contador(lector, "ataques"),
                bloqueos: Contador(lector, "bloqueos"),
                evasiones: Contador(lector, "evasiones"),
                clase: lector.GetString("clase"));
            partidas.Add(partida);
        }
        return partidas;
    }

    private static int Contador(MySqlDataReader lector, string columna)
    {
        long valor = Convert.ToInt64(lector[columna]);
        return (int)Math.Min(valor, int.MaxValue);
    }
}
