using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Input;
using Mini_Souls_2D.Datos;

namespace Mini_Souls_2D.principal;

public enum VistaPantalla { Inicio, Clases, Historial, Pausa, Resultado }
public enum AccionPantalla
{
    Ninguna, ElegirClase, VerHistorial, Salir, Caballero, Mago, VolverInicio, Continuar, Reintentar, Guardar
}

public sealed class Pantallas
{
    private class Boton
    {
        public AccionPantalla Accion { get; }
        public string Texto { get; }
        public Rectangle Zona { get; }

        public Boton(AccionPantalla accion, string texto, Rectangle zona)
        {
            Accion = accion;
            Texto = texto;
            Zona = zona;
        }
    }

    private static readonly Boton[] Inicio =
    {
        new Boton(AccionPantalla.ElegirClase, "Iniciar partida", new Rectangle(820, 374, 388, 66)),
        new Boton(AccionPantalla.VerHistorial, "Historial de combate", new Rectangle(820, 451, 388, 66))
    };
    private static readonly Boton[] Clases =
    {
        new Boton(AccionPantalla.Caballero, "Caballero", new Rectangle(86, 216, 460, 86)),
        new Boton(AccionPantalla.Mago, "Hechicero", new Rectangle(86, 314, 460, 86)),
        new Boton(AccionPantalla.VolverInicio, "Volver al menú", new Rectangle(86, 626, 185, 45))
    };
    private static readonly Boton[] Historial =
    {
        new Boton(AccionPantalla.VolverInicio, "Volver al menú", new Rectangle(64, 624, 242, 49))
    };
    private static readonly Boton[] Pausa =
    {
        new Boton(AccionPantalla.Continuar, "Reanudar partida", new Rectangle(431, 341, 418, 54)),
        new Boton(AccionPantalla.VolverInicio, "Abandonar intento", new Rectangle(431, 414, 418, 54))
    };
    private static readonly Boton[] Resultado =
    {
        new Boton(AccionPantalla.Reintentar, "Volver a jugar", new Rectangle(295, 488, 323, 54)),
        new Boton(AccionPantalla.VolverInicio, "Volver al menú", new Rectangle(638, 488, 345, 54))
    };
    private static readonly Boton[] ResultadoSinGuardar =
    {
        new Boton(AccionPantalla.Guardar, "Reintentar guardado", new Rectangle(295, 488, 240, 54)),
        new Boton(AccionPantalla.Reintentar, "Volver a jugar", new Rectangle(548, 488, 208, 54)),
        new Boton(AccionPantalla.VolverInicio, "Volver al menú", new Rectangle(769, 488, 214, 54))
    };

    private static readonly Color Panel = new(21, 18, 17);
    private static readonly Color PanelActivo = new(54, 38, 25);
    private static readonly Color Borde = new(81, 63, 45);
    private static readonly Color Oro = new(215, 167, 96);
    private static readonly Color Marfil = new(243, 229, 201);
    private static readonly Color Gris = new(195, 178, 153);
    private static readonly Color Arcilla = new(235, 146, 112);

    private readonly SpriteFont interfaz;
    private readonly SpriteFont titulo;
    private readonly Texture2D pixel;
    private readonly Menu menu;
    private readonly Texture2D umbral, emblemas, caballero, hechicero;
    private int seleccion, claseMostrada;
    private float tiempoClase;
    private VistaPantalla? vistaAnterior;
    private KeyboardState tecladoAnterior;
    private MouseState mouseAnterior;
    private bool alEntrar = true;

    public Pantallas(SpriteFont interfaz, SpriteFont titulo, Texture2D pixel, Menu menu, ContentManager recursos)
    {
        this.interfaz = interfaz;
        this.titulo = titulo;
        this.pixel = pixel;
        this.menu = menu;
        umbral = recursos.Load<Texture2D>("umbral");
        emblemas = recursos.Load<Texture2D>("barras_vida_atlas");
        caballero = recursos.Load<Texture2D>("reposo");
        hechicero = recursos.Load<Texture2D>("hechicero_reposo");
    }

    public AccionPantalla Update(VistaPantalla vista, GameTime tiempo, KeyboardState teclado,
        MouseState mouse, bool falloGuardado = false)
    {
        if (vista == VistaPantalla.Inicio) menu.Update(tiempo);
        var botones = Opciones(vista, falloGuardado);
        if (vista != vistaAnterior || alEntrar)
        {
            vistaAnterior = vista;
            seleccion = 0;
            claseMostrada = 0;
            alEntrar = false;
            tecladoAnterior = teclado;
            mouseAnterior = mouse;
        }
        seleccion = Math.Min(seleccion, botones.Length - 1);
        bool Pulsada(Keys tecla) => teclado.IsKeyDown(tecla) && tecladoAnterior.IsKeyUp(tecla);
        bool clic = mouse.LeftButton == ButtonState.Pressed && mouseAnterior.LeftButton == ButtonState.Released;
        int bajoMouse = Array.FindIndex(botones, boton => boton.Zona.Contains(mouse.Position));
        if ((mouse.Position != mouseAnterior.Position || clic) && bajoMouse >= 0) seleccion = bajoMouse;
        if (Pulsada(Keys.Up) || Pulsada(Keys.Left))
            seleccion = (seleccion + botones.Length - 1) % botones.Length;
        if (Pulsada(Keys.Down) || Pulsada(Keys.Right))
            seleccion = (seleccion + 1) % botones.Length;

        if (vista == VistaPantalla.Clases)
        {
            if (seleccion < 2) claseMostrada = seleccion;
            tiempoClase = (tiempoClase + (float)tiempo.ElapsedGameTime.TotalSeconds) % 1.2f;
        }
        var accion = AccionPantalla.Ninguna;
        if (Pulsada(Keys.Escape))
            accion = vista switch
            {
                VistaPantalla.Inicio => AccionPantalla.Salir,
                VistaPantalla.Pausa => AccionPantalla.Continuar,
                _ => AccionPantalla.VolverInicio
            };
        else if (Pulsada(Keys.Enter)) accion = botones[seleccion].Accion;
        else if (clic && bajoMouse >= 0) accion = botones[bajoMouse].Accion;

        alEntrar = accion != AccionPantalla.Ninguna;
        tecladoAnterior = teclado;
        mouseAnterior = mouse;
        return accion;
    }

    private static Boton[] Opciones(VistaPantalla vista, bool falloGuardado) => vista switch
    {
        VistaPantalla.Inicio => Inicio,
        VistaPantalla.Clases => Clases,
        VistaPantalla.Historial => Historial,
        VistaPantalla.Pausa => Pausa,
        VistaPantalla.Resultado => falloGuardado ? ResultadoSinGuardar : Resultado,
        _ => throw new ArgumentOutOfRangeException(nameof(vista))
    };

    public void Draw(VistaPantalla vista, SpriteBatch batch, EstadisticasGlobales globales = null,
        IReadOnlyList<Partida> historial = null, Partida resultado = null,
        bool falloGuardado = false, bool falloLectura = false, string origen = "SQLite local")
    {
        batch.Begin(samplerState: SamplerState.PointClamp);
        bool superpuesta = vista is VistaPantalla.Pausa or VistaPantalla.Resultado;
        if (superpuesta)
            Rect(batch, new(0, 0, 1280, 720), Color.Black * 0.76f);
        else if (vista != VistaPantalla.Clases)
            menu.Draw(batch, vista != VistaPantalla.Inicio);
        switch (vista)
        {
            case VistaPantalla.Inicio:
                DibujarInicio(batch, globales, historial, falloLectura, origen);
                break;
            case VistaPantalla.Clases:
                DibujarSeleccion(batch);
                break;
            case VistaPantalla.Historial:
                DibujarHistorial(batch, globales, historial, falloLectura, origen);
                break;
            case VistaPantalla.Pausa:
                Marco(batch, new(373, 166, 534, 368), Panel, Borde);
                Texto(batch, titulo, "Pausa", 429, 217, Marfil, 1f);
                break;
            case VistaPantalla.Resultado:
                DibujarResultado(batch, resultado, falloGuardado);
                break;
        }

        var botones = Opciones(vista, falloGuardado);
        for (int i = 0; i < botones.Length; i++)
        {
            bool activo = i == (alEntrar || vistaAnterior != vista ? 0 : seleccion);
            if (vista == VistaPantalla.Inicio)
                DibujarOpcionInicio(batch, botones[i], activo);
            else if (vista == VistaPantalla.Clases && i < 2)
                DibujarClase(batch, botones[i], activo);
            else
                DibujarBoton(batch, botones[i], activo);
        }
        batch.End();
    }

    private void DibujarInicio(SpriteBatch batch, EstadisticasGlobales globales,
        IReadOnlyList<Partida> historial, bool falloLectura, string origen)
    {
        if (falloLectura)
            Texto(batch, interfaz, "Historial no disponible", 838, 535, Arcilla, .72f);
    }

    private void DibujarOpcionInicio(SpriteBatch batch, Boton boton, bool activo)
    {
        if (!activo)
            return;
        Rectangle zona = boton.Zona;
        Rect(batch, new Rectangle(zona.X, zona.Y, zona.Width, 2), Oro);
        Rect(batch, new Rectangle(zona.X, zona.Bottom - 2, zona.Width, 2), Oro);
        Rect(batch, new Rectangle(zona.X, zona.Y, 2, zona.Height), Oro);
        Rect(batch, new Rectangle(zona.Right - 2, zona.Y, 2, zona.Height), Oro);
        if (boton.Accion == AccionPantalla.VerHistorial)
            Rect(batch, new Rectangle(821, 375, 386, 62), Color.Black * .45f);
    }

    private void Rombo(SpriteBatch batch, Vector2 centro, float tam, Color color) =>
        batch.Draw(pixel, centro, null, color, MathHelper.PiOver4, new Vector2(.5f), new Vector2(tam), SpriteEffects.None, 0);

    private void DibujarSeleccion(SpriteBatch batch)
    {
        batch.Draw(umbral, new Rectangle(0, 0, 1280, 720), Color.White);
        Rect(batch, new(62, 72, 508, 352), new Color(12, 12, 14) * .82f);
        Texto(batch, titulo, "Clases", 84, 107, Marfil, 1.22f);
        Rect(batch, new(86, 184, 457, 1), Borde);
        Rombo(batch, new Vector2(543, 184), 5, Oro);

        bool esCaballero = claseMostrada == 0;

        int cuadro = (int)(tiempoClase / .15f) % 8;
        var recorte = new Rectangle(cuadro * 96, 0, 96, 96);
        batch.Draw(esCaballero ? caballero : hechicero, new Vector2(944, 590), recorte,
            Color.White, 0, new Vector2(48, 70), 4f, SpriteEffects.None, 0);
        Rect(batch, new(0, 608, 1280, 112), Color.Black * .77f);
        Rect(batch, new(86, 608, 1108, 1), Borde);
    }

    private void DibujarClase(SpriteBatch batch, Boton boton, bool activo)
    {
        Rectangle zona = boton.Zona;
        Color borde = activo ? Oro : Borde;
        Marco(batch, zona, activo ? PanelActivo : Panel, borde);
        Rect(batch, new(zona.X + 7, zona.Y + 5, zona.Width - 14, 1), Borde);
        Rect(batch, new(zona.X + 7, zona.Bottom - 6, zona.Width - 14, 1), Borde);
        int fila = boton.Accion == AccionPantalla.Caballero ? 0 : 2;
        batch.Draw(emblemas, new Rectangle(zona.X + 17, zona.Y + 5, 66, 77),
            new Rectangle(0, fila * 48, 41, 48), activo ? Color.White : Gris);
        Texto(batch, titulo, boton.Texto, zona.X + 102, zona.Y + 19, activo ? Marfil : Gris, .86f);
        if (activo)
            Rombo(batch, new Vector2(zona.Right - 29, zona.Center.Y), 9, Oro);
    }

    private void DibujarHistorial(SpriteBatch batch, EstadisticasGlobales globales,
        IReadOnlyList<Partida> historial, bool fallo, string origen)
    {
        Texto(batch, titulo, "Historial de combate", 64, 36, Marfil, 0.9f);
        Texto(batch, interfaz, origen, 1010, 52, Oro, .82f);
        if (fallo)
        {
            Texto(batch, interfaz, "No se pudo leer el historial en " + origen + ".", 66, 180, Arcilla, 1f);
            return;
        }
        Dato(batch, 66, 129, "Intentos", (globales?.Intentos ?? 0).ToString());
        Dato(batch, 365, 129, "Victorias", (globales?.Victorias ?? 0).ToString());
        Dato(batch, 665, 129, "Derrotas", (globales?.Derrotas ?? 0).ToString());
        Dato(batch, 965, 129, "Mejor victoria", globales?.MejorTiempo is TimeSpan t ? Tiempo(t) : "Sin récord");
        Rect(batch, new(64, 229, 1152, 1), Borde);
        if (historial == null || historial.Count == 0)
        {
            Texto(batch, interfaz, "Todavía no hay partidas registradas.", 66, 292, Marfil, 1f);
            return;
        }
        string[] titulos = { "Fecha", "Clase", "Resultado", "Combate", "Daño causado", "Daño recibido", "Ataques", "Bloqueos", "Evasiones" };
        int[] columnas = { 78, 236, 347, 463, 572, 713, 857, 974, 1090 };
        for (int j = 0; j < columnas.Length; j++)
            Texto(batch, interfaz, titulos[j], columnas[j], 251, Oro, 0.75f);
        for (int i = 0; i < Math.Min(7, historial.Count); i++)
        {
            int y = 289 + 43 * i;
            if (i % 2 == 0) Rect(batch, new(64, y - 3, 1152, 41), Panel);
            Partida p = historial[i];
            string[] valores =
            {
                p.Fecha.ToLocalTime().ToString("dd/MM/yy  HH:mm"), p.Clase switch { "mago" => "Hechicero", "caballero" => "Caballero", _ => "-" },
                p.Victoria ? "Victoria" : "Derrota",
                Tiempo(p.TiempoCombate), p.DanioCausado.ToString(), p.DanioRecibido.ToString(),
                p.Ataques.ToString(), p.Bloqueos.ToString(), p.Evasiones.ToString()
            };
            for (int j = 0; j < valores.Length; j++)
                Texto(batch, interfaz, valores[j], columnas[j], y + 4, j == 2 && p.Victoria ? Oro : Marfil, 0.78f);
        }
    }

    private void DibujarResultado(SpriteBatch batch, Partida p, bool fallo)
    {
        Marco(batch, new(250, 83, 780, 518), Panel, Borde);
        bool victoria = p?.Victoria == true;
        Texto(batch, titulo, victoria ? "Victoria" : "Has caído", 293, 115, victoria ? Oro : Marfil, 1.05f);
        Rect(batch, new(295, 208, 688, 1), Borde);
        if (p != null)
        {
            Dato(batch, 295, 237, "Tiempo de combate", Tiempo(p.TiempoCombate));
            Dato(batch, 552, 237, "Daño causado", p.DanioCausado.ToString());
            Dato(batch, 797, 237, "Daño recibido", p.DanioRecibido.ToString());
            Dato(batch, 295, 338, "Ataques", p.Ataques.ToString());
            Dato(batch, 552, 338, "Bloqueos", p.Bloqueos.ToString());
            Dato(batch, 797, 338, "Evasiones", p.Evasiones.ToString());
        }
        Texto(batch, interfaz, fallo ? "No se pudo guardar este intento." : "Intento guardado en el historial.",
            295, 437, fallo ? Arcilla : Gris, 0.78f);
    }

    private void Dato(SpriteBatch batch, int x, int y, string etiqueta, string valor)
    {
        Texto(batch, interfaz, etiqueta, x, y, Gris, 0.78f);
        Texto(batch, titulo, valor, x, y + 28, Marfil, 0.60f);
    }

    private void DibujarBoton(SpriteBatch batch, Boton boton, bool activo)
    {
        var zona = boton.Zona;
        Marco(batch, zona, activo ? PanelActivo : Panel, activo ? Oro : Borde);
        if (activo) Rect(batch, new(zona.X, zona.Y, 3, zona.Height), Oro);
        float escala = Math.Min(0.94f, (zona.Width - 38) / interfaz.MeasureString(boton.Texto).X);
        float y = zona.Y + (zona.Height - interfaz.LineSpacing * escala) / 2f;
        Texto(batch, interfaz, boton.Texto, zona.X + 19, y, activo ? Marfil : Gris, escala);
    }

    private static string Tiempo(TimeSpan tiempo) =>
        $"{(int)tiempo.TotalMinutes:00}:{tiempo.Seconds:00}";

    private void Marco(SpriteBatch batch, Rectangle r, Color relleno, Color borde)
    {
        Rect(batch, r, borde);
        Rect(batch, new(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2), relleno);
    }

    private void Rect(SpriteBatch batch, Rectangle r, Color color) => batch.Draw(pixel, r, color);

    private static void Texto(SpriteBatch batch, SpriteFont fuente, string texto,
        float x, float y, Color color, float escala) =>
        batch.DrawString(fuente, texto, new Vector2(x, y), color, 0f, Vector2.Zero,
            escala, SpriteEffects.None, 0f);
}
