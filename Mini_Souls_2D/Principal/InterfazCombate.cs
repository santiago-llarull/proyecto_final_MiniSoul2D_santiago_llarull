using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Mini_Souls_2D.Enemigos;
using Mini_Souls_2D.personaje;

namespace Mini_Souls_2D.principal;

public sealed class InterfazCombate
{
    private readonly SpriteFont cuerpo, titulo;
    private readonly Texture2D pixel, barrasVida, rellenoVida;
    private static readonly Color Tinta = new(13, 10, 10);
    private static readonly Color Hueso = new(240, 226, 198);
    private static readonly Color Oro = new(209, 159, 91);
    private static readonly Color Laton = new(103, 77, 48);
    private static readonly Color Suave = new(199, 181, 155);
    private static readonly Color Sangre = new(154, 39, 34);
    private static readonly Color Energia = new(74, 113, 76);
    public InterfazCombate(SpriteFont cuerpo, SpriteFont titulo, Texture2D pixel, Texture2D barrasVida, Texture2D rellenoVida)
    {
        this.cuerpo = cuerpo;
        this.titulo = titulo;
        this.pixel = pixel;
        this.barrasVida = barrasVida;
        this.rellenoVida = rellenoVida;
    }

    public void Draw(SpriteBatch b, Personaje p, ColosoDeLaCeniza jefe, float avisoZona, float avisoDaño,
        string lugar, string indicacion, int enemigos)
    {
        if (avisoDaño > 0)
            BordeDaño(b, avisoDaño / .24f);

        Sombra(b, 18, 14, 650, 108);
        int fila = p.ADistancia ? 3 : 1;
        b.Draw(barrasVida, new Rectangle(20, 16, 640, 96), new Rectangle(0, fila * 48, 320, 48), Color.White);
        int lleno = rellenoVida.Width * p.Vida / p.VidaMaxima;
        if (lleno > 0)
            b.Draw(rellenoVida, new Rectangle(104, 54, lleno * 2, 12), new Rectangle(0, 0, lleno, 6), Color.White);
        Texto(b, p.ADistancia ? "Hechicero" : "Caballero", 105, 17, Oro, .56f, titulo);
        Texto(b, $"{p.Vida}/{p.VidaMaxima}", 580, 24, Hueso, .72f);
        Barra(b, 106, 84, 305, 8, p.Estamina / p.EstaminaMaxima, p.Fatigado ? new Color(153, 110, 58) : Energia);
        Texto(b, "Estamina", 427, 76, Suave, .65f);
        string estado = p.EstaCurando ? "Bebiendo Estus" : p.Fatigado ? "Fatiga" :
            p.EstaHaciendoParry ? "Desvío" : p.EstaCubriendo ? "En guardia" : "";
        Texto(b, estado, 104, 100, Suave, .71f);
        DibujarEstus(b, p.Frascos);

        Sombra(b, 975, 21, 281, 67);
        Texto(b, lugar, 989, 27, Hueso, .43f, titulo);
        Texto(b, "ESC  Pausa    ·    Enemigos: " + enemigos, 990, 60, Suave, .62f);

        if (jefe != null && jefe.EstaVivo && Vector2.Distance(p.Posicion, jefe.Posicion) < 650)
        {
            Sombra(b, 248, 603, 784, 91);
            Centrado(b, titulo, "Coloso de la Ceniza", 640, 607, Hueso, .63f);
            Barra(b, 280, 652, 720, 13, jefe.vida / (float)jefe.VidaMaxima, Sangre);
            Centrado(b, cuerpo, jefe.Aviso, 640, 674, Oro, .76f);
        }

        if (!string.IsNullOrEmpty(indicacion))
            Cartel(b, indicacion, 548);

        if (avisoZona > .05f)
        {
            float opacidad = Math.Min(1, avisoZona * 1.8f);
            Centrado(b, titulo, lugar, 642, 121, Color.Black * opacidad, .82f);
            Centrado(b, titulo, lugar, 640, 118, Hueso * opacidad, .82f);
            Caja(b, 550, 177, 180, 1, Oro * (.85f * opacidad));
            Rombo(b, new Vector2(640, 177), 5, Oro * opacidad);
        }
    }

    private void DibujarEstus(SpriteBatch b, int cantidad)
    {
        Sombra(b, 29, 584, 129, 106);
        Caja(b, 41, 599, 57, 57, Laton);
        Caja(b, 43, 601, 53, 53, new Color(25, 19, 17));
        var cristal = cantidad > 0 ? new Color(230, 154, 64) : Laton;
        Caja(b, 66, 610, 9, 5, Suave);
        Caja(b, 67, 615, 7, 9, cristal);
        Caja(b, 63, 622, 15, 4, cristal);
        Caja(b, 60, 626, 21, 13, cristal);
        Caja(b, 64, 639, 13, 3, Laton);
        if (cantidad > 0)
            Caja(b, 64, 627, 4, 8, Hueso * .7f);
        Texto(b, cantidad.ToString(), 111, 614, Hueso, 1f, titulo);
        Texto(b, "[F] Estus", 45, 670, Oro, .72f);
    }

    private void BordeDaño(SpriteBatch b, float fuerza)
    {
        for (int i = 0; i < 18; i++)
        {
            Color ceniza = Sangre * (fuerza * (1 - i / 18f) * .22f);
            Caja(b, 0, i * 4, 1280, 4, ceniza);
            Caja(b, 0, 716 - i * 4, 1280, 4, ceniza);
            Caja(b, i * 4, 0, 4, 720, ceniza);
            Caja(b, 1276 - i * 4, 0, 4, 720, ceniza);
        }
    }

    private void Cartel(SpriteBatch b, string texto, int y)
    {
        int ancho = (int)cuerpo.MeasureString(texto).X + 48;
        Sombra(b, (1280 - ancho) / 2, y, ancho, 49);
        Centrado(b, cuerpo, texto, 640, y + 10, Oro, 1);
    }

    private void Barra(SpriteBatch b, int x, int y, int ancho, int alto, float fraccion, Color color)
    {
        Caja(b, x - 4, y - 3, ancho + 8, alto + 6, new Color(34, 24, 20));
        Caja(b, x - 2, y - 2, ancho + 4, alto + 4, Oro);
        Caja(b, x - 1, y - 1, ancho + 2, alto + 2, new Color(42, 28, 24));
        Caja(b, x, y, ancho, alto, new Color(22, 15, 15));
        int lleno = (int)(ancho * MathHelper.Clamp(fraccion, 0, 1));
        for (int i = 0; i < alto && lleno > 0; i++)
            Caja(b, x, y + i, lleno, 1, Color.Lerp(color * .61f, color, MathF.Sin(MathF.PI * (i + 1) / (alto + 1))));
        Caja(b, x, y - 2, ancho, 1, Oro * .56f);
        Rombo(b, new Vector2(x - 4, y + alto / 2f), 5, Oro);
        Rombo(b, new Vector2(x + ancho + 4, y + alto / 2f), 5, Laton);
    }

    private void Texto(SpriteBatch b, string texto, int x, int y, Color color, float escala, SpriteFont fuente = null) =>
        b.DrawString(fuente ?? cuerpo, texto, new Vector2(x, y), color, 0, Vector2.Zero, escala, SpriteEffects.None, 0);

    private static void Centrado(SpriteBatch b, SpriteFont fuente, string texto, float x, float y, Color color, float escala) =>
        b.DrawString(fuente, texto, new Vector2(x, y), color, 0,
            new Vector2(fuente.MeasureString(texto).X / 2, 0), escala, SpriteEffects.None, 0);

    private void Sombra(SpriteBatch b, int x, int y, int ancho, int alto) =>
        Caja(b, x, y, ancho, alto, Tinta * .88f);

    private void Caja(SpriteBatch b, int x, int y, int ancho, int alto, Color color) =>
        b.Draw(pixel, new Rectangle(x, y, ancho, alto), color);

    private void Rombo(SpriteBatch b, Vector2 centro, float tam, Color color) =>
        b.Draw(pixel, centro, null, color, MathHelper.PiOver4, new Vector2(.5f), new Vector2(tam), SpriteEffects.None, 0);
}
