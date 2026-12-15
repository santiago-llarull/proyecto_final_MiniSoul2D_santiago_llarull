USE mini_souls_2d;

DELIMITER //

CREATE OR REPLACE PROCEDURE sp_registrar_partida(
    IN p_id CHAR(36) CHARACTER SET ascii COLLATE ascii_bin,
    IN p_alias VARCHAR(32),
    IN p_clase VARCHAR(24) CHARACTER SET ascii COLLATE ascii_bin,
    IN p_arena VARCHAR(24) CHARACTER SET ascii COLLATE ascii_bin,
    IN p_fin DATETIME(3), IN p_resultado VARCHAR(8), IN p_ms INT UNSIGNED,
    IN p_causado INT UNSIGNED, IN p_recibido INT UNSIGNED, IN p_ataques INT UNSIGNED,
    IN p_bloqueos INT UNSIGNED, IN p_evasiones INT UNSIGNED
)
BEGIN
    DECLARE v_jugador INT UNSIGNED;
    DECLARE v_clase TINYINT UNSIGNED;
    DECLARE v_arena SMALLINT UNSIGNED;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION
    BEGIN
        ROLLBACK;
        RESIGNAL;
    END;

    START TRANSACTION;
    SET p_alias = TRIM(p_alias);
    INSERT INTO jugador (alias) VALUES (p_alias)
    ON DUPLICATE KEY UPDATE id = id;

    SELECT id INTO v_jugador FROM jugador WHERE alias = p_alias;
    SET v_clase = (SELECT id FROM clase WHERE codigo = p_clase);
    SET v_arena = (SELECT id FROM arena WHERE codigo = p_arena);

    IF v_clase IS NULL OR v_arena IS NULL THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Clase o arena desconocida';
    END IF;
    IF p_resultado IS NULL OR p_resultado NOT IN ('victoria', 'derrota')
        OR (p_resultado = 'victoria' AND p_causado = 0) THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Resultado de partida inválido';
    END IF;

    INSERT INTO partida (id, jugador_id, clase_id, arena_id, fin_utc, resultado, duracion_ms)
    VALUES (p_id, v_jugador, v_clase, v_arena, p_fin, p_resultado, p_ms)
    ON DUPLICATE KEY UPDATE id = id;

    INSERT INTO metricas_partida (partida_id, danio_causado, danio_recibido, ataques, bloqueos, evasiones)
    VALUES (p_id, p_causado, p_recibido, p_ataques, p_bloqueos, p_evasiones)
    ON DUPLICATE KEY UPDATE partida_id = partida_id;

    IF NOT EXISTS (
        SELECT 1 FROM v_historial_partidas
        WHERE id = p_id AND alias = p_alias AND clase = p_clase AND arena = p_arena
          AND fin_utc = p_fin AND resultado = p_resultado AND duracion_ms = p_ms
          AND danio_causado = p_causado AND danio_recibido = p_recibido
          AND ataques = p_ataques AND bloqueos = p_bloqueos AND evasiones = p_evasiones
    ) THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Ya hay otra partida con ese identificador';
    END IF;
    COMMIT;
END//

CREATE OR REPLACE PROCEDURE sp_listar_partidas(IN p_alias VARCHAR(32), IN p_limite INT)
BEGIN
    IF p_limite IS NULL THEN
        SET p_limite = 10;
    ELSEIF p_limite < 0 THEN
        SET p_limite = 0;
    ELSEIF p_limite > 100 THEN
        SET p_limite = 100;
    END IF;

    SELECT * FROM v_historial_partidas
    WHERE alias = p_alias
    ORDER BY fin_utc DESC, id DESC
    LIMIT p_limite;
END//

CREATE OR REPLACE PROCEDURE sp_informe_clases(IN p_alias VARCHAR(32))
BEGIN
    DECLARE terminado BOOLEAN DEFAULT FALSE;
    DECLARE id_clase TINYINT UNSIGNED;
    DECLARE nombre_clase VARCHAR(24);
    DECLARE id_jugador INT UNSIGNED;
    DECLARE clases CURSOR FOR SELECT id, codigo FROM clase ORDER BY codigo;
    DECLARE CONTINUE HANDLER FOR NOT FOUND SET terminado = TRUE;

    SET id_jugador = (SELECT id FROM jugador WHERE alias = p_alias);
    DROP TEMPORARY TABLE IF EXISTS tmp_ms2_informe_clases;
    CREATE TEMPORARY TABLE tmp_ms2_informe_clases (
        clase VARCHAR(24), intentos BIGINT, victorias BIGINT, mejor_ms INT UNSIGNED
    );

    OPEN clases;
    recorrer: LOOP
        FETCH clases INTO id_clase, nombre_clase;
        IF terminado THEN
            LEAVE recorrer;
        END IF;

        INSERT INTO tmp_ms2_informe_clases
        SELECT nombre_clase, COUNT(*),
            COUNT(CASE WHEN resultado = 'victoria' THEN 1 END),
            MIN(CASE WHEN resultado = 'victoria' THEN duracion_ms END)
        FROM partida
        WHERE jugador_id = id_jugador AND clase_id = id_clase;
    END LOOP;
    CLOSE clases;

    SELECT * FROM tmp_ms2_informe_clases ORDER BY clase;
    DROP TEMPORARY TABLE tmp_ms2_informe_clases;
END//

DELIMITER ;
