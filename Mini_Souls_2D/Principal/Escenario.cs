using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Mini_Souls_2D.principal
{
    public enum Zona { Pasillo = 4, Patio = 1, Arena = 2 }

    public class PasoEntreZonas
    {
        public Vector2 Posicion;
        public Rectangle Area;
        public Zona Destino;
        public Vector2 Entrada;
        public string Texto;

        public PasoEntreZonas(Vector2 posicion, Zona destino, Vector2 entrada, string texto, Rectangle area)
        {
            Posicion = posicion;
            Area = area;
            Destino = destino;
            Entrada = entrada;
            Texto = texto;
        }
    }

    public class Escenario
    {
        private readonly Texture2D fondo;
        private readonly List<Rectangle> suelo = new List<Rectangle>();
        private readonly List<Rectangle> obstaculos = new List<Rectangle>();
        public string Nombre { get; private set; }
        public Rectangle[] Paredes { get; private set; }
        public List<PasoEntreZonas> Pasos { get; } = new List<PasoEntreZonas>();
        public List<Vector2> Enemigos { get; } = new List<Vector2>();
        public Vector2 Hoguera { get; private set; }
        public Vector2 Inicio { get; private set; }
        public int Ancho => fondo.Width * 3 / 2;
        public int Alto => fondo.Height * 3 / 2;
        public Zona Zona { get; }

        public Escenario(Texture2D fondo, Zona zona)
        {
            this.fondo = fondo;
            Zona = zona;
            switch (zona)
            {
                case Zona.Patio:
                    Nombre = "Patio";
                    Suelo(190, 205, 620, 605); Suelo(425, 795, 150, 157);
                    Suelo(465, 120, 90, 100);
                    Hoguera = Punto(500, 480);
                    foreach (int y in new[] { 270, 425, 575 })
                    {
                        Obstaculo(235, y - 20, 35, 40);
                        Obstaculo(730, y - 20, 35, 40);
                    }
                    Inicio = Punto(500, 518);
                    Paso(500, 155, Zona.Pasillo, 145, 154, "Volver al pasillo");
                    Paso(510, 875, Zona.Arena, 525, 260, "Entrar a la arena", Rectangulo(425, 814, 150, 138));
                    break;
                case Zona.Arena:
                    Nombre = "Arena";
                    Suelo(170, 235, 665, 565); Suelo(470, 790, 155, 145);
                    Suelo(440, 115, 170, 145);
                    Inicio = Punto(525, 285);
                    foreach (int y in new[] { 260, 400, 540, 690 })
                    {
                        Obstaculo(225, y - 20, 35, 40);
                        Obstaculo(715, y - 20, 35, 40);
                    }
                    Paso(525, 170, Zona.Patio, 510, 815, "Volver al patio");
                    break;
                case Zona.Pasillo:
                    Nombre = "Pasillo";
                    Suelo(580, 150, 135, 850); Suelo(200, 130, 510, 60);
                    Suelo(95, 137, 110, 42); Suelo(183, 109, 243, 79); Suelo(370, 735, 230, 55);
                    Inicio = Punto(650, 930);
                    Paso(145, 154, Zona.Patio, 500, 205, "Entrar al patio de la hoguera", Rectangulo(95, 137, 88, 42));
                    Paso(304, 149, Zona.Patio, 500, 205, "Entrar al patio de la hoguera", Rectangulo(183, 109, 243, 79));
                    Guardia(650, 690); Guardia(650, 430); Guardia(440, 765);
                    break;
            }
            CrearParedes();
        }

        public Vector2 Punto(float x, float y)
        {
            return new Vector2(x * Ancho / 1000f, y * Alto / 1000f);
        }

        private Rectangle Rectangulo(int x, int y, int ancho, int alto)
        {
            Point inicio = Punto(x, y).ToPoint();
            Point fin = Punto(x + ancho, y + alto).ToPoint();
            return new Rectangle(inicio.X, inicio.Y, fin.X - inicio.X, fin.Y - inicio.Y);
        }

        private void Suelo(int x, int y, int ancho, int alto)
        {
            suelo.Add(new Rectangle((int)(x * Ancho / 1000f), (int)(y * Alto / 1000f),
                (int)(ancho * Ancho / 1000f), (int)(alto * Alto / 1000f)));
        }

        private void Guardia(float x, float y)
        {
            Enemigos.Add(Punto(x, y));
        }

        private void Obstaculo(int x, int y, int ancho, int alto)
        {
            obstaculos.Add(new Rectangle((int)(x * Ancho / 1000f), (int)(y * Alto / 1000f),
                (int)(ancho * Ancho / 1000f), (int)(alto * Alto / 1000f)));
        }

        private void Paso(int x, int y, Zona destino, int entradaX, int entradaY, string texto, Rectangle area = default)
        {
            Pasos.Add(new PasoEntreZonas(Punto(x, y), destino, new Vector2(entradaX, entradaY), texto, area));
        }

        private void CrearParedes()
        {
            var xs = new List<int> { -100, 0, Ancho, Ancho + 100 };
            var ys = new List<int> { -100, 0, Alto, Alto + 100 };
            foreach (Rectangle rect in suelo)
            {
                if (!xs.Contains(rect.Left)) xs.Add(rect.Left);
                if (!xs.Contains(rect.Right)) xs.Add(rect.Right);
                if (!ys.Contains(rect.Top)) ys.Add(rect.Top);
                if (!ys.Contains(rect.Bottom)) ys.Add(rect.Bottom);
            }
            xs.Sort();
            ys.Sort();
            var paredes = new List<Rectangle>();
            for (int x = 0; x < xs.Count - 1; x++)
                for (int y = 0; y < ys.Count - 1; y++)
                {
                    var rect = new Rectangle(xs[x], ys[y], xs[x + 1] - xs[x], ys[y + 1] - ys[y]);
                    bool libre = false;
                    foreach (Rectangle piso in suelo)
                        if (piso.Contains(rect.Center))
                            libre = true;
                    if (!libre)
                        paredes.Add(rect);
                }
            paredes.AddRange(obstaculos);
            Paredes = paredes.ToArray();
        }

        public void Draw(SpriteBatch batch)
        {
            batch.Draw(fondo, new Rectangle(0, 0, Ancho, Alto), Color.White);
        }
    }
}
