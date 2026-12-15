using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Mini_Souls_2D.herramientas;
using Mini_Souls_2D.personaje;

namespace Mini_Souls_2D.Enemigos
{
    internal class NoMuerto : Enemigo
    {
        private enum Estado
        {
            Quieto,
            Paso,
            Pausa,
            Ataque,
            Aturdido
        }

        private const int VidaInicial = 50;
        private const int DañoAtaque = 10;
        private const int MultiplicadorAturdido = 5;
        private const float RadioDeteccion = 400f;
        private const float AlcanceAtaque = 65f;
        private const float DistanciaPaso = 40f;
        private const float RadioHitbox = 21f;
        private const float TamañoDibujo = 120f;
        private const int Columnas = 8;
        private const int Filas = 4;
        private const int CuadroImpactoAtaque = 3;
        private const int CuadroImpactoAtaqueAvance = 4;

        private static readonly TimeSpan DuracionPaso = TimeSpan.FromSeconds(0.20);
        private static readonly TimeSpan PausaEntrePasos = TimeSpan.FromSeconds(0.25);
        private static readonly TimeSpan DuracionAturdimiento = TimeSpan.FromSeconds(1.7);
        private static readonly TimeSpan CooldownAtaque = TimeSpan.FromSeconds(2);
        private static readonly TimeSpan TiempoPorCuadroAtaque = TimeSpan.FromMilliseconds(80);
        private static readonly TimeSpan DuracionAtaque = TiempoPorCuadroAtaque * Columnas;

        private readonly Texture2D aturdido;
        private Estado estado = Estado.Quieto;
        private Personaje objetivo;
        private Rectangle[] paredesDelMapa;
        private TimeSpan tiempoActual;
        private TimeSpan inicioEstado;
        private TimeSpan ataqueDisponibleEn;
        private Vector2 origenPaso;
        private Vector2 destinoPaso;
        private int filaActual;
        private bool impactoRegistrado;
        private bool ataqueDesdePaso;

        public Vector2 PosicionSpawn { get; }
        public override HitboxCircular Hitbox => new HitboxCircular((Vector2)Posicion, RadioHitbox);
        public bool DetectoJugador { get; private set; }
        public bool EstaAtacando => estado == Estado.Ataque;
        public bool EstaAturdido => estado == Estado.Aturdido;

        private TimeSpan TiempoEnEstado => tiempoActual - inicioEstado;

        public NoMuerto(Texture2D caminar, Texture2D ataque, Texture2D ataqueAvance,
            Texture2D aturdido, Vector2 posicionSpawn)
        {
            Movimiento = caminar ?? throw new ArgumentNullException(nameof(caminar));
            Ataque = ataque ?? throw new ArgumentNullException(nameof(ataque));
            AtaqueEnMovimento = ataqueAvance ?? throw new ArgumentNullException(nameof(ataqueAvance));
            this.aturdido = aturdido ?? throw new ArgumentNullException(nameof(aturdido));
            PosicionSpawn = posicionSpawn;
            Posicion.X = posicionSpawn.X;
            Posicion.Y = posicionSpawn.Y;
            VidaMaxima = VidaInicial;
            vida = VidaMaxima;
            daño = DañoAtaque;
            EstaVivo = true;
        }

        public override void Update(Personaje jugador, Rectangle[] paredes, GameTime gameTime)
        {
            if (!EstaVivo)
                return;

            TimeSpan transcurrido = gameTime.ElapsedGameTime;
            if (transcurrido < TimeSpan.Zero)
                throw new ArgumentOutOfRangeException(nameof(gameTime));

            tiempoActual += transcurrido;
            objetivo = jugador;
            paredesDelMapa = paredes;

            if (EstaAturdido)
            {
                if (TiempoEnEstado < DuracionAturdimiento)
                    return;

                CambiarEstado(Estado.Quieto);
            }

            if (EstaAtacando)
            {
                ActualizarAtaque();
                return;
            }

            if (objetivo == null || !objetivo.EstaVivo)
            {
                CambiarEstado(Estado.Quieto);
                return;
            }

            Vector2 haciaJugador = objetivo.Posicion - (Vector2)Posicion;
            float distanciaCuadrada = haciaJugador.LengthSquared();

            if (!DetectoJugador)
            {
                if (distanciaCuadrada >= RadioDeteccion * RadioDeteccion)
                    return;

                for (int paso = 1; paso < 20; paso++)
                {
                    Vector2 punto = Vector2.Lerp(Posicion, jugador.Posicion, paso / 20f);
                    foreach (Rectangle pared in paredes)
                        if (pared.Contains(punto))
                            return;
                }
                DetectoJugador = true;
            }

            if (distanciaCuadrada <= AlcanceAtaque * AlcanceAtaque)
            {
                atacar();
                if (estado == Estado.Paso)
                    CambiarEstado(Estado.Pausa);

                return;
            }

            moverse();
        }

        public override void moverse()
        {
            if (!EstaVivo || !DetectoJugador || EstaAturdido || EstaAtacando
                || objetivo == null || !objetivo.EstaVivo)
                return;

            Vector2 haciaJugador = objetivo.Posicion - (Vector2)Posicion;
            if (haciaJugador.LengthSquared() <= AlcanceAtaque * AlcanceAtaque)
                return;

            if (estado == Estado.Paso)
            {
                ActualizarPaso(paredesDelMapa);
                return;
            }

            if (estado == Estado.Pausa && TiempoEnEstado < PausaEntrePasos)
                return;

            IniciarPaso(haciaJugador);
        }

        private void IniciarPaso(Vector2 haciaJugador)
        {
            float distancia = haciaJugador.Length();
            float distanciaPaso = Math.Min(DistanciaPaso, distancia - (AlcanceAtaque - 1f));
            origenPaso = Posicion;
            destinoPaso = origenPaso + haciaJugador * (distanciaPaso / distancia);
            Orientar(haciaJugador);
            CambiarEstado(Estado.Paso);
        }

        private void ActualizarPaso(Rectangle[] paredes)
        {
            float progreso = Math.Min(1f, (float)(TiempoEnEstado / DuracionPaso));
            Vector2 siguiente = Vector2.Lerp(origenPaso, destinoPaso, progreso);

            if (!DesplazarHasta(siguiente, paredes) || progreso >= 1f)
                CambiarEstado(Estado.Pausa);
        }

        private bool DesplazarHasta(Vector2 destino, Rectangle[] paredes)
        {
            Vector2 desde = Posicion;
            int tramos = Math.Max(1, (int)Math.Ceiling(Vector2.Distance(desde, destino) / 8f));
            var hitbox = Hitbox;

            for (int tramo = 1; tramo <= tramos; tramo++)
            {
                hitbox.Centro = Vector2.Lerp(desde, destino, tramo / (float)tramos);
                if (objetivo != null && objetivo.EstaVivo)
                {
                    var cuerpoJugador = new HitboxCircular(objetivo.Posicion, objetivo.Hitbox.Radio);
                    if (hitbox.IntersectaConCirculo(cuerpoJugador)
                        && Vector2.DistanceSquared(hitbox.Centro, cuerpoJugador.Centro)
                            <= Vector2.DistanceSquared(Posicion, cuerpoJugador.Centro))
                        return false;
                }

                if (paredes != null)
                {
                    foreach (Rectangle pared in paredes)
                        if (hitbox.IntersectaConRectangulo(pared))
                            return false;
                }

                Posicion.X = hitbox.Centro.X;
                Posicion.Y = hitbox.Centro.Y;
            }

            return true;
        }

        public override void atacar()
        {
            if (!EstaVivo || EstaAturdido || EstaAtacando || !ObjetivoEnRango())
                return;

            Orientar(objetivo.Posicion - (Vector2)Posicion);
            if (tiempoActual < ataqueDisponibleEn)
                return;
            bool pasoReciente = estado == Estado.Paso
                || (estado == Estado.Pausa && TiempoEnEstado < PausaEntrePasos);
            ataqueDesdePaso = pasoReciente && (Vector2)Posicion != origenPaso;
            impactoRegistrado = false;
            ataqueDisponibleEn = tiempoActual + CooldownAtaque;
            CambiarEstado(Estado.Ataque);
        }

        private void ActualizarAtaque()
        {
            TimeSpan transcurrido = TiempoEnEstado;
            int cuadroImpacto = ataqueDesdePaso ? CuadroImpactoAtaqueAvance : CuadroImpactoAtaque;
            if (!impactoRegistrado && transcurrido >= TiempoPorCuadroAtaque * cuadroImpacto)
            {
                impactoRegistrado = true;
                if (ObjetivoEnRango() && new HitboxCircular(Posicion, AlcanceAtaque).Caja.Intersects(objetivo.CajaDaño))
                    objetivo.RecibirDaño(daño, this);
            }
            if (EstaAtacando && transcurrido >= DuracionAtaque)
                CambiarEstado(Estado.Quieto);
        }

        private bool ObjetivoEnRango()
        {
            return objetivo != null && objetivo.EstaVivo
                && Vector2.DistanceSquared(Posicion, objetivo.Posicion) <= AlcanceAtaque * AlcanceAtaque;
        }

        public override void RecibirDaño(int cantidad)
        {
            if (!EstaVivo || cantidad <= 0)
                return;

            if (!EstaAtacando)
                ataqueDisponibleEn = tiempoActual + CooldownAtaque;

            long dañoRecibido = (long)cantidad * (EstaAturdido ? MultiplicadorAturdido : 1);
            vida = (int)Math.Max(0L, vida - dañoRecibido);

            if (vida == 0)
            {
                EstaVivo = false;
                CambiarEstado(Estado.Quieto);
            }
        }

        public override void aturdir()
        {
            if (EstaVivo)
                CambiarEstado(Estado.Aturdido);
        }

        private void CambiarEstado(Estado siguiente)
        {
            estado = siguiente;
            inicioEstado = tiempoActual;
        }

        private void Orientar(Vector2 direccion)
        {
            if (direccion == Vector2.Zero)
                return;

            if (Math.Abs(direccion.X) >= Math.Abs(direccion.Y))
                filaActual = direccion.X < 0f ? 2 : 3;
            else
                filaActual = direccion.Y < 0f ? 1 : 0;
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            if (!EstaVivo)
                return;
            Texture2D textura = Ataque;
            int cuadro = 0;

            if (EstaAturdido)
            {
                textura = aturdido;
                cuadro = CuadroDurante(DuracionAturdimiento);
            }
            else if (EstaAtacando)
            {
                textura = ataqueDesdePaso ? AtaqueEnMovimento : Ataque;
                cuadro = CuadroDurante(DuracionAtaque);
            }
            else if (estado == Estado.Paso)
            {
                textura = Movimiento;
                cuadro = CuadroDurante(DuracionPaso);
            }

            int ancho = textura.Width / Columnas;
            int alto = textura.Height / Filas;
            var recorte = new Rectangle(cuadro * ancho, filaActual * alto, ancho, alto);
            var centro = new Vector2(ancho / 2f, alto / 2f);
            float escala = TamañoDibujo / MathHelper.Max(ancho, alto);

            spriteBatch.Draw(textura, Posicion, recorte, Color.White, 0f, centro, escala, SpriteEffects.None, 0f);
        }

        private int CuadroDurante(TimeSpan duracion)
        {
            return (int)Math.Min(Columnas - 1, TiempoEnEstado.Ticks * Columnas / duracion.Ticks);
        }
    }
}
