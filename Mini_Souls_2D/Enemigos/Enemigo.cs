using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Mini_Souls_2D.personaje;
using Mini_Souls_2D.herramientas;
using System;

namespace Mini_Souls_2D.Enemigos
{
    public abstract class Enemigo
    {
        public Vector2 Posicion;
        public Texture2D Movimiento;
        public Texture2D Ataque;
        public Texture2D AtaqueEnMovimento;
        public int vida;
        public int daño;

        public Boolean EstaVivo;

        public abstract HitboxCircular Hitbox { get; }
        public Rectangle CajaDaño => Hitbox.Caja;

        public int VidaMaxima { get; protected set; }
        protected virtual int AlturaBarra => 62;

        public void DibujarVida(SpriteBatch batch, Texture2D pixel)
        {
            int ancho = this is ColosoDeLaCeniza ? 100 : 50;
            int x = (int)Posicion.X - ancho / 2;
            int y = (int)Posicion.Y - AlturaBarra;
            batch.Draw(pixel, new Rectangle(x - 1, y - 1, ancho + 2, 7), new Color(167, 137, 94));
            batch.Draw(pixel, new Rectangle(x, y, ancho, 5), new Color(39, 28, 27));
            batch.Draw(pixel, new Rectangle(x, y, ancho * vida / VidaMaxima, 5), new Color(179, 46, 48));
        }

        public abstract void moverse();

        public abstract void atacar();

        public abstract void Update(Personaje jugador, Rectangle[] paredes, GameTime gameTime);

        public abstract void Draw(SpriteBatch spriteBatch);

        public abstract void RecibirDaño(int cantidad);

        public abstract void aturdir();

    }
}
