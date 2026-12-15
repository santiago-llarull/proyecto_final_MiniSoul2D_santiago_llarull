using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Mini_Souls_2D.principal;

public class Menu
{
    private readonly Texture2D fondo;
    private readonly Texture2D pixel;
    private float reloj;

    public Menu(Texture2D fondo, Texture2D pixel)
    {
        this.fondo = fondo;
        this.pixel = pixel;
    }

    public void Update(GameTime tiempo)
    {
        reloj = (reloj + (float)tiempo.ElapsedGameTime.TotalSeconds) % 2.56f;
    }

    public void Draw(SpriteBatch batch, bool secundario)
    {
        int cuadro = (int)(reloj / .08f) % 32;
        var recorte = new Rectangle(cuadro % 4 * 904, cuadro / 4 * 435, 904, 435);
        batch.Draw(fondo, new Rectangle(0, 52, 1280, 616), recorte, Color.White);
        if (secundario)
            batch.Draw(pixel, new Rectangle(0, 0, 1280, 720), Color.Black * .88f);
    }
}
