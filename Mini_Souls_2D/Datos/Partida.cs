using System;

namespace Mini_Souls_2D.Datos;

public class Partida
{
    public Guid Id { get; }
    public DateTimeOffset Fecha { get; }
    public bool Victoria { get; }
    public TimeSpan TiempoCombate { get; }
    public int DanioCausado { get; }
    public int DanioRecibido { get; }
    public int Ataques { get; }
    public int Bloqueos { get; }
    public int Evasiones { get; }
    public string Clase { get; }

    public Partida(Guid id, DateTimeOffset fecha, bool victoria, TimeSpan tiempoCombate,
        int danioCausado, int danioRecibido, int ataques, int bloqueos, int evasiones,
        string clase = null)
    {
        Id = id;
        Fecha = fecha;
        Victoria = victoria;
        TiempoCombate = tiempoCombate;
        DanioCausado = danioCausado;
        DanioRecibido = danioRecibido;
        Ataques = ataques;
        Bloqueos = bloqueos;
        Evasiones = evasiones;
        Clase = clase;
    }
}
