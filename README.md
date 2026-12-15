# Mini Souls 2D

Juego de combate táctico en vista cenital para Windows. Elegí caballero o hechicero, recorré el pasillo y el patio de la hoguera y enfrentá al Coloso de la Ceniza.

**Proyecto de Santiago Llarull.** [Video de la primera versión](https://youtu.be/FwLm2FJKm8A)

## Jugar en Windows

Extraé la entrega completa. Los lanzadores de la carpeta `Jugar` requieren Windows x64 y el runtime de escritorio de .NET 8 o superior.

- **Jugar con MariaDB.cmd** inicia una instancia portátil en `127.0.0.1:33127`, carga los scripts del trabajo práctico y cierra el servidor al salir del juego. Si falta el motor, el lanzador descarga MariaDB Community Server 11.4.14 y verifica la huella SHA-256. El motor, la base y las cuentas locales se guardan en `%LOCALAPPDATA%\Mini Souls 2D\MariaDB`.
- **Jugar.cmd** arranca el juego directamente. Usa SQLite si no hay una conexión MariaDB configurada. La base de partidas sin servidor se guarda en `partidas.sqlite` junto al juego o en `%LOCALAPPDATA%\Mini Souls 2D` si la carpeta es de solo lectura.

Los historiales de MariaDB y SQLite se guardan por separado. El menú muestra qué base usa la partida. Conservá la carpeta `Content`, las bibliotecas y los scripts junto a los lanzadores.

| Control | Acción |
| --- | --- |
| W, A, S, D | Moverse |
| Ratón | Apuntar |
| Clic izquierdo | Atacar con espada o lanzar un proyectil |
| Mantener clic derecho | Alzar el escudo de frente |
| Espacio | Rodar en la dirección de movimiento. Al estar quieto, rodar hacia atrás |
| V | Desviar un golpe frontal en el momento del impacto |
| F | Beber Estus. Cada intento empieza con dos frascos |
| E | Cruzar puertas y descansar en la hoguera |
| F11 | Alternar entre pantalla completa y ventana |
| Esc | Pausar o reanudar durante la partida |
| Flechas y Enter, o clic | Elegir en los menús |

El juego usa los sprites aportados para el caballero y el hechicero, incluidas las animaciones de aparición y parry. La magia azul persigue al enemigo visible más cercano y choca contra paredes y columnas. Si el objetivo cae, puede buscar otro.

Empezás al sur del pasillo. Avanzá hacia el norte y doblá a la izquierda. Pulsá E en cualquier escalón o en la puerta del fondo para entrar al patio de la hoguera. La hoguera está en el centro del patio. Por la puerta sur llegás a la sala del Coloso. La victoria se registra al terminar su animación de caída.

Hay tres guardianes en el pasillo y un jefe en la sala. El patio es seguro. Cada enemigo vivo tiene una barra sobre la cabeza.

Acercate a la hoguera y pulsá E para descansar. Recuperás vida, estamina y dos frascos. Descansar repone los enemigos comunes. Si morís y elegís «Volver a jugar», reaparecés en la última hoguera activada durante esa partida. Si todavía no descansaste, reaparecés en el pasillo. Al empezar otra partida o cerrar y volver a abrir el juego, empezás en el pasillo. El historial conserva el tiempo y las estadísticas de los intentos que terminan en victoria o derrota.

El menú usa los 32 cuadros del GIF aportado, con dos botones y controles por ratón o teclado. Escape permite salir desde el inicio. La vida usa la barra con el emblema de la clase elegida y la estamina una barra verde.

## Trabajo práctico de base de datos

En `Base de datos` están el informe con los dos modelos, los scripts SQL numerados y el registro de las pruebas. El sistema registra partidas por perfil, clase y arena. Guarda el resultado y las métricas en una transacción y deduplica los reintentos de guardado por UUID. El tiempo y los contadores de acciones se acumulan cuando hay un enemigo vivo a menos de 500 unidades durante el juego activo. El daño corresponde al acumulado del intento. La victoria se registra al vencer al Coloso y la derrota al morir.

El esquema local está en `Base de datos/SQLite/esquema.sql`. En `Mini_Souls_2D/Datos`, `Partida.cs` define los datos de un intento. Los métodos `Guardar`, `ObtenerHistorial` y `ObtenerEstadisticas` están en `HistorialPartidas.cs` para SQLite y en `HistorialMariaDb.cs` para MariaDB.

Para instalar en un servidor existente, usá MariaDB 11.4 o compatible, ejecutá `01_esquema.sql` a `05_roles.sql` por orden con una cuenta administradora y probá `06_demostracion.sql`. El archivo `07_estado.sql` consulta el estado del esquema. Los siete usuarios del SQL tienen claves de ejemplo para la instancia de prácticas. El lanzador portátil les genera nuevas claves aleatorias.

El juego lee `MINISOULS_MARIADB` como cadena ADO.NET y `MINISOULS_PERFIL` como alias de hasta 32 caracteres. Para un servidor administrado usá una cuenta con el rol `rol_ms2_juego` y mantené su clave en la configuración del entorno. Si falla la descarga automática, descargá y extraé el ZIP oficial. Con `MINISOULS_BIN_MARIADB` podés indicar la ruta a la carpeta `bin` extraída.

- [Instalación portátil de MariaDB](https://mariadb.com/docs/server/server-management/install-and-upgrade-mariadb/installing-mariadb/binary-packages/installing-mariadb-windows-zip-packages)
- [Roles de MariaDB](https://mariadb.com/docs/server/security/user-account-management/roles/roles_overview)
- [Opciones de conexión de MySqlConnector](https://mysqlconnector.net/connection-options/)

## Compilar desde el código

Desde la carpeta de la solución, este comando compila e inicia el juego con el SDK de .NET 8 o compatible.

```powershell
dotnet run --project .\Mini_Souls_2D\Mini_Souls_2D.csproj -c Release
```

En Visual Studio, abrí `Mini_Souls_2D.slnx` o el proyecto `.csproj`. La primera compilación restaura MonoGame WindowsDX, MySqlConnector, Microsoft.Data.Sqlite y la herramienta de contenido MGCB desde NuGet.

Para iniciar la base portátil desde el código, agregá `-- --mariadb` al comando `dotnet run`.

Para generar los dos lanzadores con sus recursos, ejecutá este comando.

```powershell
dotnet publish .\Mini_Souls_2D\Mini_Souls_2D.csproj -c Release -o .\Jugar
```

## Recursos de juego

Los nuevos personajes, sus apariciones, el proyectil, los tres fondos del nivel y el GIF del menú son los archivos aportados para esta actualización. El juego conserva el enemigo hueco y el Coloso de la versión anterior.

Los sprites del caballero y del hechicero usan celdas de 96 × 96, ocho columnas y cuatro direcciones. La aparición tiene una sola fila. MonoGame dibuja cada cuadro completo con su pivote. El menú guarda los 32 cuadros en un atlas de cuatro columnas y ocho filas. Los fondos mantienen sus proporciones y tienen áreas transitables y colisiones definidas en Escenario.cs.
