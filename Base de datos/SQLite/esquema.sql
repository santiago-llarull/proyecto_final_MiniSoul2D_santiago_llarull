CREATE TABLE IF NOT EXISTS HistorialPartidas (
    id TEXT PRIMARY KEY NOT NULL,
    fecha TEXT NOT NULL,
    resultado TEXT NOT NULL CHECK (resultado IN ('Victoria', 'Derrota')),
    tiempo_combate REAL NOT NULL CHECK (tiempo_combate >= 0),
    danio_causado INTEGER NOT NULL CHECK (danio_causado >= 0),
    danio_recibido INTEGER NOT NULL CHECK (danio_recibido >= 0),
    cantidad_ataques INTEGER NOT NULL CHECK (cantidad_ataques >= 0),
    cantidad_bloqueos INTEGER NOT NULL CHECK (cantidad_bloqueos >= 0),
    cantidad_evasiones INTEGER NOT NULL CHECK (cantidad_evasiones >= 0),
    clase TEXT CHECK (clase IN ('caballero', 'mago'))
);

CREATE INDEX IF NOT EXISTS HistorialPorFecha ON HistorialPartidas(fecha DESC);

CREATE TABLE IF NOT EXISTS EstadisticasGlobales (
    id INTEGER PRIMARY KEY CHECK (id = 1),
    intentos INTEGER NOT NULL DEFAULT 0,
    victorias INTEGER NOT NULL DEFAULT 0,
    derrotas INTEGER NOT NULL DEFAULT 0,
    mejor_tiempo REAL
);

INSERT OR IGNORE INTO EstadisticasGlobales (id) VALUES (1);

CREATE TRIGGER IF NOT EXISTS ActualizarEstadisticas
AFTER INSERT ON HistorialPartidas
BEGIN
    UPDATE EstadisticasGlobales SET intentos = intentos + 1 WHERE id = 1;

    UPDATE EstadisticasGlobales SET victorias = victorias + 1
    WHERE id = 1 AND NEW.resultado = 'Victoria';

    UPDATE EstadisticasGlobales SET derrotas = derrotas + 1
    WHERE id = 1 AND NEW.resultado = 'Derrota';

    UPDATE EstadisticasGlobales SET mejor_tiempo = NEW.tiempo_combate
    WHERE id = 1 AND NEW.resultado = 'Victoria'
      AND (mejor_tiempo IS NULL OR NEW.tiempo_combate < mejor_tiempo);
END;
