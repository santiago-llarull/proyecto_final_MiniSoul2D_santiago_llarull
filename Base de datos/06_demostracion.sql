USE mini_souls_2d;
SET NAMES utf8mb4 COLLATE utf8mb4_unicode_ci;
START TRANSACTION;

SET @alias = CONCAT('TP_', LEFT(UUID(), 14));
SET @alias_nuevo = CONCAT(@alias, '_edit');
SET @p1 = UUID(), @p2 = UUID(), @p3 = UUID(), @p4 = UUID();
SET @cab = (SELECT id FROM clase WHERE codigo = 'caballero');
SET @mago = (SELECT id FROM clase WHERE codigo = 'mago');
SET @ceniza = (SELECT id FROM arena WHERE codigo = 'ceniza');

INSERT INTO jugador (alias) VALUES (@alias);
SET @jugador = LAST_INSERT_ID();
INSERT INTO arena (codigo, nombre, jefe) VALUES (CONCAT('tp_', @jugador), 'Sala de prueba', 'Coloso de la Ceniza');
SET @sala = LAST_INSERT_ID();

INSERT INTO partida (id, jugador_id, clase_id, arena_id, fin_utc, resultado, duracion_ms) VALUES
(@p1, @jugador, @cab, @ceniza, UTC_TIMESTAMP(3) - INTERVAL 4 MINUTE, 'victoria', 78000),
(@p2, @jugador, @cab, @ceniza, UTC_TIMESTAMP(3) - INTERVAL 3 MINUTE, 'derrota', 56000),
(@p3, @jugador, @mago, @ceniza, UTC_TIMESTAMP(3) - INTERVAL 2 MINUTE, 'derrota', 92000),
(@p4, @jugador, @cab, @ceniza, UTC_TIMESTAMP(3) - INTERVAL 1 MINUTE, 'victoria', 155000);
INSERT INTO metricas_partida VALUES
(@p1, 270, 42, 9, 3, 4), (@p2, 135, 100, 8, 2, 1),
(@p3, 232, 120, 21, 0, 7), (@p4, 270, 94, 25, 6, 13);

SELECT 'V1 Resumen' AS consulta, intentos, victorias, derrotas, tasa_victorias, mejor_ms
FROM v_resumen_jugador WHERE alias = @alias;
SELECT 'V2 Historial' AS consulta, numero_intento, clase, resultado, duracion_ms, ataques
FROM v_historial_partidas WHERE alias = @alias ORDER BY numero_intento;
SELECT 'V3 Récord' AS consulta, duracion_ms FROM v_record_personal WHERE alias = @alias;
SELECT 'V4 Daño máximo' AS consulta, danio_causado, danio_neto FROM v_mayor_danio WHERE alias = @alias;
SELECT 'V5 Derrotas sobre promedio' AS consulta, danio_recibido, danio_neto
FROM v_derrotas_sobre_promedio WHERE alias = @alias;
SELECT 'V6 Clases sin victoria' AS consulta, clase FROM v_clases_sin_victoria WHERE alias = @alias;
SELECT 'V7 Ataques eficientes' AS consulta, clase, danio_por_ataque FROM v_ataques_eficientes WHERE alias = @alias;
CALL sp_informe_clases(@alias);

SELECT 'U1' AS prueba, alias AS valor_anterior FROM jugador WHERE id = @jugador;
UPDATE jugador SET alias = @alias_nuevo WHERE id = @jugador;
SELECT 'U1' AS prueba, alias AS valor_nuevo FROM jugador WHERE id = @jugador;

SELECT 'U2' AS prueba, ataques AS valor_anterior FROM metricas_partida WHERE partida_id = @p1;
UPDATE metricas_partida SET ataques = 10 WHERE partida_id = @p1;
SELECT 'U2' AS prueba, ataques AS valor_nuevo FROM metricas_partida WHERE partida_id = @p1;

SELECT 'U3' AS prueba, resultado AS valor_anterior FROM partida WHERE id = @p2;
UPDATE partida SET resultado = 'victoria' WHERE id = @p2;
SELECT 'U3' AS prueba, resultado AS valor_nuevo FROM partida WHERE id = @p2;

DELETE FROM partida WHERE id = @p3;
SELECT 'D1' AS prueba, COUNT(*) AS metricas_restantes
FROM metricas_partida WHERE partida_id = @p3;

DELETE FROM jugador WHERE id = @jugador;
SELECT 'D2' AS prueba, COUNT(*) AS partidas_anonimizadas
FROM partida WHERE id IN (@p1, @p2, @p4) AND jugador_id IS NULL;

DELETE FROM arena WHERE id = @sala;
SELECT 'D3' AS prueba, COUNT(*) AS arenas_restantes
FROM arena WHERE id = @sala;

SELECT operacion, antes, despues
FROM auditoria_partida WHERE partida_ref IN (@p2, @p3) AND operacion IN ('resultado', 'baja') ORDER BY id;

ROLLBACK;
SELECT 'ROLLBACK' AS operacion, COUNT(*) AS filas_de_prueba_restantes
FROM partida WHERE id IN (@p1, @p2, @p3, @p4);
