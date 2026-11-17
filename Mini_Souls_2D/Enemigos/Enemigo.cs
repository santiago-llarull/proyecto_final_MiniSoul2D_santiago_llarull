using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Mini_Souls_2D.personaje;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;
using Vector2 = System.Numerics.Vector2;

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

        public abstract void moverse();

        public abstract void atacar();

        public abstract void Update(Personaje jugador, Rectangle[] paredes, GameTime gameTime);

        public abstract void Draw(SpriteBatch spriteBatch);
       
        public abstract void RecibirDaño(int cantidad);

        public abstract void aturdir();

    }
}
