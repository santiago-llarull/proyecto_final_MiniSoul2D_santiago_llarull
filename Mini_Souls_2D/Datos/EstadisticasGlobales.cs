using System;

namespace Mini_Souls_2D.Datos;

public class EstadisticasGlobales
{
    public int Intentos { get; }
    public int Victorias { get; }
    public int Derrotas { get; }
    public TimeSpan? MejorTiempo { get; }

    public EstadisticasGlobales(int intentos, int victorias, int derrotas, TimeSpan? mejorTiempo)
    {
        Intentos = intentos;
        Victorias = victorias;
        Derrotas = derrotas;
        MejorTiempo = mejorTiempo;
    }
}
