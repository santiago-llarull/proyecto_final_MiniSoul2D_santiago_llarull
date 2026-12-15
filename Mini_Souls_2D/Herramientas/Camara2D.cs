using Microsoft.Xna.Framework;

namespace Mini_Souls_2D.herramientas
{
    public class Camara2D
    {
        public Matrix Transformacion { get; private set; }

        public void Actualizar(Vector2 objetivo, int anchoPantalla, int altoPantalla, int anchoMapa = 1254, int altoMapa = 1254)
        {
            float zoom = MathHelper.Max(1.15f, anchoPantalla / (float)anchoMapa);
            Vector2 mitad = new Vector2(anchoPantalla, altoPantalla) / (2 * zoom);
            Vector2 centro = Vector2.Clamp(objetivo, mitad, new Vector2(anchoMapa, altoMapa) - mitad);
            Transformacion = Matrix.CreateTranslation(-centro.X, -centro.Y, 0)
                * Matrix.CreateScale(zoom, zoom, 1)
                * Matrix.CreateTranslation(anchoPantalla / 2f, altoPantalla / 2f, 0);
        }
    }
}
