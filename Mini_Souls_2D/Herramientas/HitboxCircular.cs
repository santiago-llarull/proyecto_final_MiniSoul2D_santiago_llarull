using Microsoft.Xna.Framework;

namespace Mini_Souls_2D.herramientas
{
    public struct HitboxCircular
    {
        public Vector2 Centro;
        public float Radio;
        public Rectangle Caja => new Rectangle((int)System.Math.Floor(Centro.X - Radio),
            (int)System.Math.Floor(Centro.Y - Radio), (int)System.Math.Ceiling(Radio * 2f),
            (int)System.Math.Ceiling(Radio * 2f));

        public HitboxCircular(Vector2 centro, float radio)
        {
            Centro = centro;
            Radio = radio;
        }

        public bool IntersectaConCirculo(HitboxCircular otro)
        {
            float sumaRadios = Radio + otro.Radio;
            return Vector2.DistanceSquared(Centro, otro.Centro) < sumaRadios * sumaRadios;
        }

        public bool IntersectaConRectangulo(Rectangle rect)
        {
            float puntoMasCercanoX = MathHelper.Clamp(Centro.X, rect.Left, rect.Right);
            float puntoMasCercanoY = MathHelper.Clamp(Centro.Y, rect.Top, rect.Bottom);
            float distanciaX = Centro.X - puntoMasCercanoX;
            float distanciaY = Centro.Y - puntoMasCercanoY;
            float distanciaAlCuadrado = (distanciaX * distanciaX) + (distanciaY * distanciaY);

            return distanciaAlCuadrado < (Radio * Radio);
        }
    }
}
