using System.Collections.Generic;

namespace Mini_Souls_2D.Datos;

public interface IHistorialPartidas
{
    string Origen { get; }
    void Guardar(Partida partida);
    EstadisticasGlobales ObtenerEstadisticas();
    IReadOnlyList<Partida> ObtenerHistorial(int limite = 10);
}
