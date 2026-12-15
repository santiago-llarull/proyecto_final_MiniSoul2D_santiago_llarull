CREATE DATABASE IF NOT EXISTS mini_souls_2d CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
USE mini_souls_2d;

CREATE TABLE IF NOT EXISTS jugador (
    id INT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
    alias VARCHAR(32) NOT NULL UNIQUE,
    creado_utc DATETIME(3) NOT NULL DEFAULT (UTC_TIMESTAMP(3)),
    CONSTRAINT ck_alias_limpio CHECK (
        CHAR_LENGTH(alias) BETWEEN 1 AND 32
        AND CHAR_LENGTH(alias) = CHAR_LENGTH(TRIM(alias))
    )
) ENGINE = InnoDB;

CREATE TABLE IF NOT EXISTS clase (
    id TINYINT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
    codigo VARCHAR(24) CHARACTER SET ascii COLLATE ascii_bin NOT NULL UNIQUE,
    nombre VARCHAR(36) NOT NULL,
    estilo ENUM('cercano', 'distancia') NOT NULL
) ENGINE = InnoDB;

CREATE TABLE IF NOT EXISTS arena (
    id SMALLINT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
    codigo VARCHAR(24) CHARACTER SET ascii COLLATE ascii_bin NOT NULL UNIQUE,
    nombre VARCHAR(64) NOT NULL,
    jefe VARCHAR(64) NOT NULL
) ENGINE = InnoDB;

CREATE TABLE IF NOT EXISTS partida (
    id CHAR(36) CHARACTER SET ascii COLLATE ascii_bin PRIMARY KEY,
    jugador_id INT UNSIGNED NULL,
    clase_id TINYINT UNSIGNED NOT NULL,
    arena_id SMALLINT UNSIGNED NOT NULL,
    fin_utc DATETIME(3) NOT NULL,
    resultado ENUM('victoria', 'derrota') NOT NULL,
    duracion_ms INT UNSIGNED NOT NULL,
    CONSTRAINT ck_duracion_positiva CHECK (duracion_ms > 0),
    CONSTRAINT ck_resultado CHECK (resultado IN ('victoria', 'derrota')),
    CONSTRAINT fk_base_jugador FOREIGN KEY (jugador_id)
        REFERENCES jugador(id) ON DELETE RESTRICT ON UPDATE RESTRICT,
    CONSTRAINT fk_base_clase FOREIGN KEY (clase_id)
        REFERENCES clase(id) ON DELETE RESTRICT ON UPDATE RESTRICT,
    CONSTRAINT fk_base_arena FOREIGN KEY (arena_id)
        REFERENCES arena(id) ON DELETE RESTRICT ON UPDATE RESTRICT,
    INDEX ix_partida_reciente (jugador_id, fin_utc, id),
    INDEX ix_partida_record (jugador_id, resultado, duracion_ms)
) ENGINE = InnoDB;

CREATE TABLE IF NOT EXISTS metricas_partida (
    partida_id CHAR(36) CHARACTER SET ascii COLLATE ascii_bin PRIMARY KEY,
    danio_causado INT UNSIGNED NOT NULL,
    danio_recibido INT UNSIGNED NOT NULL,
    ataques INT UNSIGNED NOT NULL,
    bloqueos INT UNSIGNED NOT NULL,
    evasiones INT UNSIGNED NOT NULL,
    CONSTRAINT fk_base_metricas FOREIGN KEY (partida_id)
        REFERENCES partida(id) ON DELETE RESTRICT ON UPDATE RESTRICT
) ENGINE = InnoDB;

CREATE TABLE IF NOT EXISTS auditoria_partida (
    id BIGINT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
    partida_ref CHAR(36) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,
    operacion ENUM('alta', 'resultado', 'baja') NOT NULL,
    antes ENUM('victoria', 'derrota') NULL,
    despues ENUM('victoria', 'derrota') NULL,
    ocurrido_utc DATETIME(3) NOT NULL DEFAULT (UTC_TIMESTAMP(3)),
    INDEX ix_auditoria_partida (partida_ref, id)
) ENGINE = InnoDB;

INSERT INTO clase (codigo, nombre, estilo) VALUES
    ('caballero', 'Caballero', 'cercano'), ('mago', 'Mago', 'distancia')
ON DUPLICATE KEY UPDATE codigo = VALUES(codigo);

INSERT INTO arena (codigo, nombre, jefe)
VALUES ('ceniza', 'Cámara de ceniza', 'Coloso de la Ceniza')
ON DUPLICATE KEY UPDATE codigo = VALUES(codigo);
