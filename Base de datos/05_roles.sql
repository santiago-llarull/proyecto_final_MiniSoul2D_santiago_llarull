USE mini_souls_2d;

CREATE ROLE IF NOT EXISTS rol_ms2_juego, rol_ms2_analista, rol_ms2_operador;

GRANT EXECUTE ON PROCEDURE mini_souls_2d.sp_registrar_partida TO rol_ms2_juego;
GRANT EXECUTE ON PROCEDURE mini_souls_2d.sp_listar_partidas TO rol_ms2_juego;
GRANT SELECT ON mini_souls_2d.v_resumen_jugador TO rol_ms2_juego;

GRANT SELECT ON mini_souls_2d.v_resumen_jugador TO rol_ms2_analista;
GRANT SELECT ON mini_souls_2d.v_historial_partidas TO rol_ms2_analista;
GRANT SELECT ON mini_souls_2d.v_record_personal TO rol_ms2_analista;
GRANT SELECT ON mini_souls_2d.v_mayor_danio TO rol_ms2_analista;
GRANT SELECT ON mini_souls_2d.v_derrotas_sobre_promedio TO rol_ms2_analista;
GRANT SELECT ON mini_souls_2d.v_clases_sin_victoria TO rol_ms2_analista;
GRANT SELECT ON mini_souls_2d.v_ataques_eficientes TO rol_ms2_analista;
GRANT EXECUTE ON FUNCTION mini_souls_2d.fn_tasa_victorias TO rol_ms2_analista;
GRANT EXECUTE ON FUNCTION mini_souls_2d.fn_mejor_victoria_ms TO rol_ms2_analista;
GRANT EXECUTE ON FUNCTION mini_souls_2d.fn_danio_neto TO rol_ms2_analista;
GRANT EXECUTE ON FUNCTION mini_souls_2d.fn_danio_por_ataque TO rol_ms2_analista;
GRANT EXECUTE ON PROCEDURE mini_souls_2d.sp_informe_clases TO rol_ms2_analista;

GRANT SELECT, INSERT, UPDATE, DELETE ON mini_souls_2d.jugador TO rol_ms2_operador;
GRANT SELECT, INSERT, UPDATE, DELETE ON mini_souls_2d.clase TO rol_ms2_operador;
GRANT SELECT, INSERT, UPDATE, DELETE ON mini_souls_2d.arena TO rol_ms2_operador;
GRANT SELECT, INSERT, UPDATE, DELETE ON mini_souls_2d.partida TO rol_ms2_operador;
GRANT SELECT, INSERT, UPDATE, DELETE ON mini_souls_2d.metricas_partida TO rol_ms2_operador;
GRANT SELECT ON mini_souls_2d.auditoria_partida TO rol_ms2_operador;

CREATE USER IF NOT EXISTS 'ms2_juego'@'localhost' IDENTIFIED BY 'Muestra-Soles-j9Kw67Vp!';
CREATE USER IF NOT EXISTS 'ms2_demo'@'localhost' IDENTIFIED BY 'Muestra-Soles-d3Hm84Ns!';
CREATE USER IF NOT EXISTS 'ms2_analista'@'localhost' IDENTIFIED BY 'Muestra-Soles-a4Qf91Zt!';
CREATE USER IF NOT EXISTS 'ms2_informes'@'localhost' IDENTIFIED BY 'Muestra-Soles-i8Ru37Jm!';
CREATE USER IF NOT EXISTS 'ms2_operador'@'localhost' IDENTIFIED BY 'Muestra-Soles-o5Xn76Lc!';
CREATE USER IF NOT EXISTS 'ms2_soporte'@'localhost' IDENTIFIED BY 'Muestra-Soles-s1Bc29Pr!';
CREATE USER IF NOT EXISTS 'ms2_auditor'@'localhost' IDENTIFIED BY 'Muestra-Soles-v6Ye48Rh!';

GRANT rol_ms2_juego TO 'ms2_juego'@'localhost';
SET DEFAULT ROLE rol_ms2_juego FOR 'ms2_juego'@'localhost';
GRANT rol_ms2_juego TO 'ms2_demo'@'localhost';
SET DEFAULT ROLE rol_ms2_juego FOR 'ms2_demo'@'localhost';
GRANT rol_ms2_analista TO 'ms2_analista'@'localhost';
SET DEFAULT ROLE rol_ms2_analista FOR 'ms2_analista'@'localhost';
GRANT rol_ms2_analista TO 'ms2_informes'@'localhost';
SET DEFAULT ROLE rol_ms2_analista FOR 'ms2_informes'@'localhost';
GRANT rol_ms2_operador TO 'ms2_operador'@'localhost';
SET DEFAULT ROLE rol_ms2_operador FOR 'ms2_operador'@'localhost';
GRANT rol_ms2_operador TO 'ms2_soporte'@'localhost';
SET DEFAULT ROLE rol_ms2_operador FOR 'ms2_soporte'@'localhost';
GRANT SELECT (operacion, ocurrido_utc) ON mini_souls_2d.auditoria_partida TO 'ms2_auditor'@'localhost';
