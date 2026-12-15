USE mini_souls_2d;

CREATE OR REPLACE FUNCTION fn_tasa_victorias(p_jugador INT UNSIGNED)
RETURNS DECIMAL(5,2) READS SQL DATA
RETURN (
    SELECT COALESCE(ROUND(AVG(CASE WHEN resultado = 'victoria' THEN 100 ELSE 0 END), 2), 0)
    FROM partida
    WHERE jugador_id = p_jugador
);

CREATE OR REPLACE FUNCTION fn_mejor_victoria_ms(p_jugador INT UNSIGNED)
RETURNS INT UNSIGNED READS SQL DATA
RETURN (
    SELECT MIN(duracion_ms)
    FROM partida
    WHERE jugador_id = p_jugador AND resultado = 'victoria'
);

CREATE OR REPLACE FUNCTION fn_danio_neto(p_partida CHAR(36) CHARACTER SET ascii COLLATE ascii_bin)
RETURNS BIGINT READS SQL DATA
RETURN (
    SELECT CAST(danio_causado AS SIGNED) - CAST(danio_recibido AS SIGNED)
    FROM metricas_partida
    WHERE partida_id = p_partida
);

CREATE OR REPLACE FUNCTION fn_danio_por_ataque(p_partida CHAR(36) CHARACTER SET ascii COLLATE ascii_bin)
RETURNS DECIMAL(12,2) READS SQL DATA
RETURN (
    SELECT ROUND(danio_causado / ataques, 2)
    FROM metricas_partida
    WHERE partida_id = p_partida AND ataques > 0
);

CREATE OR REPLACE VIEW v_resumen_jugador AS
SELECT j.id AS jugador_id, j.alias,
    (SELECT COUNT(*) FROM partida WHERE jugador_id = j.id) AS intentos,
    (SELECT COUNT(*) FROM partida WHERE jugador_id = j.id AND resultado = 'victoria') AS victorias,
    (SELECT COUNT(*) FROM partida WHERE jugador_id = j.id AND resultado = 'derrota') AS derrotas,
    fn_tasa_victorias(j.id) AS tasa_victorias,
    fn_mejor_victoria_ms(j.id) AS mejor_ms
FROM jugador AS j;

CREATE OR REPLACE VIEW v_historial_partidas AS
SELECT p.id, j.alias, c.codigo AS clase, a.codigo AS arena, p.fin_utc, p.resultado, p.duracion_ms,
    m.danio_causado, m.danio_recibido, m.ataques, m.bloqueos, m.evasiones,
    CASE WHEN p.jugador_id IS NOT NULL THEN (
        SELECT COUNT(*) FROM partida AS anterior
        WHERE anterior.jugador_id = p.jugador_id
          AND (anterior.fin_utc, anterior.id) <= (p.fin_utc, p.id)
    ) END AS numero_intento
FROM partida AS p
LEFT JOIN jugador AS j ON j.id = p.jugador_id
JOIN clase AS c ON c.id = p.clase_id
JOIN arena AS a ON a.id = p.arena_id
JOIN metricas_partida AS m ON m.partida_id = p.id;

CREATE OR REPLACE VIEW v_record_personal AS
SELECT j.alias, p.id, p.duracion_ms, p.fin_utc
FROM jugador AS j
JOIN partida AS p ON p.jugador_id = j.id
WHERE p.id = (
    SELECT id FROM partida
    WHERE jugador_id = j.id AND resultado = 'victoria'
    ORDER BY duracion_ms, fin_utc, id
    LIMIT 1
);

CREATE OR REPLACE VIEW v_mayor_danio AS
SELECT h.alias, h.id, h.danio_causado, fn_danio_neto(h.id) AS danio_neto
FROM v_historial_partidas AS h
WHERE h.danio_causado = (
    SELECT MAX(danio_causado) FROM v_historial_partidas WHERE alias = h.alias
);

CREATE OR REPLACE VIEW v_derrotas_sobre_promedio AS
SELECT h.id, h.alias, h.arena, h.danio_recibido, fn_danio_neto(h.id) AS danio_neto
FROM v_historial_partidas AS h
WHERE h.resultado = 'derrota' AND h.danio_recibido > (
    SELECT AVG(danio_recibido) FROM v_historial_partidas
    WHERE arena = h.arena AND resultado = 'derrota'
);

CREATE OR REPLACE VIEW v_clases_sin_victoria AS
SELECT j.alias, c.codigo AS clase, c.nombre
FROM jugador AS j CROSS JOIN clase AS c
WHERE NOT EXISTS (
    SELECT 1 FROM partida
    WHERE jugador_id = j.id AND clase_id = c.id AND resultado = 'victoria'
);

CREATE OR REPLACE VIEW v_ataques_eficientes AS
SELECT h.id, h.alias, h.clase, fn_danio_por_ataque(h.id) AS danio_por_ataque
FROM v_historial_partidas AS h
WHERE h.resultado = 'victoria' AND fn_danio_por_ataque(h.id) > (
    SELECT AVG(fn_danio_por_ataque(id)) FROM v_historial_partidas
    WHERE clase = h.clase AND resultado = 'victoria'
);
