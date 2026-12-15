USE mini_souls_2d;

ALTER TABLE partida
    DROP FOREIGN KEY IF EXISTS fk_base_jugador,
    ADD CONSTRAINT fk_partida_jugador FOREIGN KEY IF NOT EXISTS (jugador_id)
        REFERENCES jugador(id) ON DELETE SET NULL ON UPDATE CASCADE;

ALTER TABLE partida
    DROP FOREIGN KEY IF EXISTS fk_base_clase,
    ADD CONSTRAINT fk_partida_clase FOREIGN KEY IF NOT EXISTS (clase_id)
        REFERENCES clase(id) ON DELETE RESTRICT ON UPDATE CASCADE;

ALTER TABLE partida
    DROP FOREIGN KEY IF EXISTS fk_base_arena,
    ADD CONSTRAINT fk_partida_arena FOREIGN KEY IF NOT EXISTS (arena_id)
        REFERENCES arena(id) ON DELETE RESTRICT ON UPDATE CASCADE;

ALTER TABLE metricas_partida
    DROP FOREIGN KEY IF EXISTS fk_base_metricas,
    ADD CONSTRAINT fk_metricas_partida FOREIGN KEY IF NOT EXISTS (partida_id)
        REFERENCES partida(id) ON DELETE CASCADE ON UPDATE RESTRICT;

DELIMITER //

CREATE OR REPLACE TRIGGER partida_validar_alta
BEFORE INSERT ON partida FOR EACH ROW
BEGIN
    IF NEW.id NOT REGEXP '^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$'
        OR NEW.fin_utc > UTC_TIMESTAMP(3) + INTERVAL 5 MINUTE THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'UUID inválido o fecha futura';
    END IF;
END//

CREATE OR REPLACE TRIGGER partida_validar_cambio
BEFORE UPDATE ON partida FOR EACH ROW
BEGIN
    IF NEW.id <> OLD.id OR NEW.fin_utc > UTC_TIMESTAMP(3) + INTERVAL 5 MINUTE THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'UUID inmutable o fecha futura';
    END IF;
END//

CREATE OR REPLACE TRIGGER partida_auditar_alta
AFTER INSERT ON partida FOR EACH ROW
INSERT INTO auditoria_partida (partida_ref, operacion, despues)
VALUES (NEW.id, 'alta', NEW.resultado)//

CREATE OR REPLACE TRIGGER partida_auditar_resultado
AFTER UPDATE ON partida FOR EACH ROW
BEGIN
    IF NEW.resultado <> OLD.resultado THEN
        INSERT INTO auditoria_partida (partida_ref, operacion, antes, despues)
        VALUES (OLD.id, 'resultado', OLD.resultado, NEW.resultado);
    END IF;
END//

CREATE OR REPLACE TRIGGER partida_auditar_baja
AFTER DELETE ON partida FOR EACH ROW
INSERT INTO auditoria_partida (partida_ref, operacion, antes)
VALUES (OLD.id, 'baja', OLD.resultado)//

DELIMITER ;
