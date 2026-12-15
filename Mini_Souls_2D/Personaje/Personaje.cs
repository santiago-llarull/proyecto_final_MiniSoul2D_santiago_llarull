using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Mini_Souls_2D.Enemigos;
using Mini_Souls_2D.herramientas;
using System;
using System.Collections;
using System.Collections.Generic;

namespace Mini_Souls_2D.personaje
{
    public class Personaje
    {
        public Vector2 Posicion { get; set; }
        public float Velocidad { get; set; }
        public HitboxCircular Hitbox;
        public Action<int, Vector2> AlAtacar;

        public int Vida { get; private set; }
        public int VidaMaxima { get; }
        public Rectangle CajaDaño => new HitboxCircular(Posicion, Hitbox.Radio).Caja;
        public bool ADistancia { get; }
        public float EstaminaMaxima => 100f;
        public float Estamina { get; private set; } = 100f;
        public bool Fatigado { get; private set; }
        public int Frascos { get; private set; } = 2;
        public int FrascosUsados { get; private set; }
        public bool EstaCurando => tiempoCuracion > 0f;
        public int DañoInfligido { get; private set; }
        public int DañoRecibido { get; private set; }
        public int AtaquesRealizados { get; private set; }
        public int EsquivasRealizadas { get; private set; }
        public int BloqueosExitosos { get; private set; }
        public int ParadasExitosas { get; private set; }
        public bool EstaVivo => Vida > 0;
        public bool EstaAtacando { get; private set; }
        public bool EstaCubriendo { get; private set; }
        public bool EstaRodando => tiempoRodarRestante > 0f;
        public bool EstaHaciendoParry => tiempoParryRestante > 0f;
        public float CooldownParryRestante => cooldownParryRestante;

        private enum Animacion
        {
            Reposo,
            Caminar,
            Ataque,
            AtaqueAvance,
            Guardia,
            GuardiaAvance,
            Rodar,
            Parry
        }

        private const int Columnas = 8;
        private const int Filas = 4;
        private const float TamañoDibujo = 144f;
        private const int CuadroImpacto = 3;
        private const float SegundosPorCuadro = 0.08f;
        private const float ActualizacionesPorSegundo = 60f;
        private const float DuracionAtaque = 0.64f;
        private const float MomentoImpacto = 0.32f;
        private const float AlcanceAtaque = 90f;
        private const float DistanciaAtaqueAvance = 48f;
        private const int DañoAtaque = 16;
        private const int DañoProyectil = 12;
        private const float CostoAtaque = 22f;
        private const float CostoHechizo = 30f;
        private const float CostoRodar = 24f;
        private const float DuracionRodar = 0.20f;
        private const float MultiplicadorRodar = 3f;
        private const float DuracionParry = 0.23f;
        private const float CooldownParry = 1.5f;
        private const float Coseno60Grados = 0.5f;
        private const float PasoMaximoColision = 8f;

        private static readonly TimeSpan CooldownAtaque = TimeSpan.FromSeconds(0.72);

        private readonly Texture2D aparicion;
        private readonly Texture2D imagenProyectil;
        private float tiempoAparicion;
        private float tiempoAnimacionParry;
        public bool EstaApareciendo => tiempoAparicion < .9f;
        public int ProyectilesActivos => proyectiles.Count;
        private readonly Dictionary<Animacion, Texture2D> texturas;
        private ArrayList enemigosActuales;
        private Animacion animacionActual = Animacion.Reposo;
        private int filaActual;
        private int cuadroActual;
        private float tiempoCiclo;
        private KeyboardState tecladoAnterior;
        private Vector2 direccionMirada = Vector2.UnitX;
        private Vector2 direccionAtaque;
        private Vector2 direccionRodar;
        private float tiempoAtaque;
        private TimeSpan cooldownAtaqueRestante;
        private float tiempoRodarRestante;
        private float tiempoParryRestante;
        private float cooldownParryRestante;
        private bool golpeRegistrado;
        private float esperaRegeneracion;
        private float tiempoCuracion;
        private float destelloDaño;
        private readonly List<Proyectil> proyectiles = new List<Proyectil>();

        private class Proyectil
        {
            public Vector2 Posicion;
            public Vector2 Direccion;
            public float AlcanceRestante = 1100f;
            public float Tiempo;
            public Enemigo Objetivo;
        }

        public Personaje(Texture2D reposo, Texture2D caminar, Texture2D ataque,
            Texture2D ataqueAvance, Texture2D guardia, Texture2D guardiaAvance, Texture2D rodar,
            Vector2 posicionInicial, int vidaMaxima = 100, bool aDistancia = false,
            Texture2D parry = null, Texture2D aparicion = null, Texture2D proyectil = null)
        {
            if (vidaMaxima <= 0)
                throw new ArgumentOutOfRangeException(nameof(vidaMaxima));

            texturas = new Dictionary<Animacion, Texture2D>
            {
                [Animacion.Reposo] = reposo,
                [Animacion.Caminar] = caminar,
                [Animacion.Ataque] = ataque,
                [Animacion.AtaqueAvance] = ataqueAvance,
                [Animacion.Guardia] = guardia,
                [Animacion.GuardiaAvance] = guardiaAvance,
                [Animacion.Rodar] = rodar,
                [Animacion.Parry] = parry ?? guardia
            };

            this.aparicion = aparicion;
            imagenProyectil = proyectil;
            tiempoAparicion = aparicion == null ? .9f : 0f;
            Posicion = posicionInicial;
            ADistancia = aDistancia;
            Velocidad = 5f;
            VidaMaxima = vidaMaxima;
            Vida = vidaMaxima;
            Hitbox = new HitboxCircular(Posicion, 18f);
        }

        public void Update(Rectangle[] paredesDelMapa, ArrayList enemigos,
            Matrix matrizCamara, GameTime gameTime)
        {
            Update(paredesDelMapa, enemigos, matrizCamara, gameTime,
                Keyboard.GetState(), Mouse.GetState());
        }

        public void Update(Rectangle[] paredesDelMapa, ArrayList enemigos,
            Matrix matrizCamara, GameTime gameTime,
            KeyboardState teclado, MouseState mouse)
        {
            float deltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
            if (deltaTime < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(gameTime));
            }
                
            enemigosActuales = enemigos;
            bool pulsaEspacio = teclado.IsKeyDown(Keys.Space)
                && tecladoAnterior.IsKeyUp(Keys.Space);
            bool pulsaV = teclado.IsKeyDown(Keys.V)
                && tecladoAnterior.IsKeyUp(Keys.V);
            bool pulsaF = teclado.IsKeyDown(Keys.F) && tecladoAnterior.IsKeyUp(Keys.F);
            tecladoAnterior = teclado;

            Hitbox.Centro = Posicion;
            EstaCubriendo = false;
            if (!EstaVivo)
            {
                return;
            }

            if (EstaApareciendo)
            {
                tiempoAparicion += deltaTime;
                filaActual = 0;
                return;
            }

            destelloDaño = Math.Max(0f, destelloDaño - deltaTime);
            RegenerarEstamina(deltaTime, mouse.RightButton == ButtonState.Pressed);
            ActualizarProyectiles(enemigos, paredesDelMapa, deltaTime);

            Vector2 mouseMundo = Vector2.Transform(
                new Vector2(mouse.X, mouse.Y), Matrix.Invert(matrizCamara));
            Vector2 haciaMouse = mouseMundo - Posicion;
            if (haciaMouse.LengthSquared() > 0.000001f)
                direccionMirada = Vector2.Normalize(haciaMouse);

            tiempoParryRestante = Math.Max(0f, tiempoParryRestante - deltaTime);
            cooldownParryRestante = Math.Max(0f, cooldownParryRestante - deltaTime);
            cooldownAtaqueRestante -= gameTime.ElapsedGameTime;
            if (cooldownAtaqueRestante < TimeSpan.Zero)
                cooldownAtaqueRestante = TimeSpan.Zero;

            if (tiempoAnimacionParry > 0)
            {
                tiempoAnimacionParry = Math.Max(0, tiempoAnimacionParry - deltaTime);
                animacionActual = Animacion.Parry;
                cuadroActual = Math.Min(7, (int)((.55f - tiempoAnimacionParry) / .55f * 8));
                return;
            }

            if (EstaRodando)
            {
                ActualizarRodar(paredesDelMapa, deltaTime);
                return;
            }

            if (EstaAtacando)
            {
                Atacar(enemigos, paredesDelMapa, deltaTime);
                return;
            }

            if (pulsaF && !EstaCurando && !EstaHaciendoParry && Frascos > 0 && Vida < VidaMaxima)
            {
                Frascos--;
                FrascosUsados++;
                tiempoCuracion = 0.70f;
            }
            if (EstaCurando)
            {
                tiempoCuracion = Math.Max(0f, tiempoCuracion - deltaTime);
                AnimarCiclo(Animacion.Reposo, direccionMirada, deltaTime);
                if (!EstaCurando)
                    Vida = Math.Min(VidaMaxima, Vida + 45);
                return;
            }

            Vector2 movimiento = LeerMovimiento(teclado);
            if (pulsaEspacio && Rodar(movimiento))
            {
                ActualizarRodar(paredesDelMapa, deltaTime);
                return;
            }

            if (pulsaV)
            {
                Parry();
                if (tiempoAnimacionParry > 0)
                    return;
            }

            if (!EstaHaciendoParry && cooldownAtaqueRestante == TimeSpan.Zero
                && mouse.LeftButton == ButtonState.Pressed && GastarEstamina(ADistancia ? CostoHechizo : CostoAtaque))
            {
                IniciarAtaque(movimiento != Vector2.Zero);
                return;
            }

            Cubrir(mouse.RightButton == ButtonState.Pressed);
            Vector2 posicionAnterior = Posicion;
            Moverse(movimiento, paredesDelMapa, deltaTime);

            bool seMovio = Posicion != posicionAnterior;
            if (EstaCubriendo || EstaHaciendoParry)
            {
                AnimarCiclo(seMovio ? Animacion.GuardiaAvance : Animacion.Guardia,
                    direccionMirada, deltaTime);
            }
            else
            {
                AnimarCiclo(seMovio ? Animacion.Caminar : Animacion.Reposo,
                    seMovio ? movimiento : direccionMirada, deltaTime);
            }
        }

        private static Vector2 LeerMovimiento(KeyboardState teclado)
        {
            Vector2 movimiento = Vector2.Zero;
            if (teclado.IsKeyDown(Keys.W)) movimiento.Y -= 1f;
            if (teclado.IsKeyDown(Keys.S)) movimiento.Y += 1f;
            if (teclado.IsKeyDown(Keys.A)) movimiento.X -= 1f;
            if (teclado.IsKeyDown(Keys.D)) movimiento.X += 1f;

            return movimiento == Vector2.Zero
                ? Vector2.Zero : Vector2.Normalize(movimiento);
        }

        private void Moverse(Vector2 movimiento, Rectangle[] paredes, float deltaTime)
        {
            float factor = EstaCubriendo || EstaHaciendoParry ? 0.50f : Fatigado ? 0.72f : 1f;
            Desplazar(movimiento * Velocidad * factor * ActualizacionesPorSegundo * deltaTime,
                paredes);
        }

        private void IniciarAtaque(bool conAvance)
        {
            EstaAtacando = true;
            AtaquesRealizados++;
            tiempoAtaque = 0f;
            cooldownAtaqueRestante = CooldownAtaque;
            golpeRegistrado = false;
            filaActual = ObtenerFila(direccionMirada);
            direccionAtaque = direccionMirada;
            animacionActual = conAvance ? Animacion.AtaqueAvance : Animacion.Ataque;
            cuadroActual = 0;
        }

        private void Atacar(ArrayList enemigos, Rectangle[] paredes, float deltaTime)
        {
            float tiempoAnterior = tiempoAtaque;
            tiempoAtaque = Math.Min(DuracionAtaque, tiempoAtaque + deltaTime);

            if (animacionActual == Animacion.AtaqueAvance && tiempoAnterior < MomentoImpacto)
            {
                float tiempoAvance = Math.Min(tiempoAtaque, MomentoImpacto) - tiempoAnterior;
                Vector2 avance = direccionAtaque * (DistanciaAtaqueAvance * tiempoAvance / MomentoImpacto);
                Desplazar(avance, paredes);
            }
            if (tiempoAtaque < MomentoImpacto)
            {
                cuadroActual = CuadroDeProgreso(tiempoAtaque / MomentoImpacto, CuadroImpacto);
            }
            else
            {
                float progreso = (tiempoAtaque - MomentoImpacto) / (DuracionAtaque - MomentoImpacto);
                cuadroActual = CuadroImpacto + CuadroDeProgreso(progreso, Columnas - CuadroImpacto);
            }

            if (!golpeRegistrado && tiempoAtaque >= MomentoImpacto)
            {
                golpeRegistrado = true;
                if (ADistancia)
                {
                    Vector2 emision = Posicion + direccionAtaque * 34f - new Vector2(0, 28);
                    proyectiles.Add(new Proyectil
                    {
                        Posicion = emision,
                        Direccion = direccionAtaque,
                        Objetivo = BuscarObjetivo(emision, paredes)
                    });
                }
                else if (enemigos != null)
                {
                    Vector2 centroGolpe = Posicion + direccionAtaque * (AlcanceAtaque * 0.55f);
                    var cajaGolpe = new HitboxCircular(centroGolpe, AlcanceAtaque * 0.58f).Caja;
                    foreach (object elemento in enemigos.ToArray())
                    {
                        if (elemento is Enemigo enemigo && enemigo.EstaVivo
                            && cajaGolpe.Intersects(enemigo.CajaDaño)
                            && Vector2.Dot(enemigo.Posicion - Posicion, direccionAtaque) > 0f)
                        {
                            Golpear(enemigo, DañoAtaque);
                        }
                    }
                }
            }

            if (tiempoAtaque >= DuracionAtaque)
                EstaAtacando = false;
        }

        private void Cubrir(bool mantenerClickDerecho)
        {
            EstaCubriendo = mantenerClickDerecho && !EstaHaciendoParry && !Fatigado;
        }

        private bool GastarEstamina(float costo)
        {
            if (Fatigado || Estamina < costo)
                return false;
            Estamina -= costo;
            esperaRegeneracion = 0.60f;
            if (Estamina < 10f)
                Fatigado = true;
            return true;
        }

        private void RegenerarEstamina(float deltaTime, bool levantaEscudo)
        {
            float pausa = Math.Min(deltaTime, esperaRegeneracion);
            esperaRegeneracion -= pausa;
            if (EstaRodando || EstaAtacando || EstaHaciendoParry)
                return;
            float ritmo = levantaEscudo && !Fatigado ? 15f : 34f;
            Estamina = Math.Min(EstaminaMaxima, Estamina + ritmo * (deltaTime - pausa));
            if (Fatigado && Estamina >= 32f)
                Fatigado = false;
        }

        private void Golpear(Enemigo enemigo, int daño)
        {
            int vidaAnterior = enemigo.vida;
            enemigo.RecibirDaño(daño);
            int dañoReal = vidaAnterior - enemigo.vida;
            DañoInfligido += dañoReal;
            AlAtacar?.Invoke(dañoReal, enemigo.Posicion);
        }

        public void LimpiarProyectiles() => proyectiles.Clear();

        private void ActualizarProyectiles(ArrayList enemigos, Rectangle[] paredes, float deltaTime)
        {
            for (int i = proyectiles.Count - 1; i >= 0; i--)
            {
                Proyectil proyectil = proyectiles[i];
                proyectil.Tiempo += deltaTime;
                if (proyectil.Objetivo == null || !proyectil.Objetivo.EstaVivo)
                    proyectil.Objetivo = BuscarObjetivo(proyectil.Posicion, paredes);
                if (proyectil.Objetivo != null)
                {
                    Vector2 diferencia = proyectil.Objetivo.Posicion - proyectil.Posicion;
                    float angulo = MathF.Atan2(proyectil.Direccion.Y, proyectil.Direccion.X);
                    float destino = MathF.Atan2(diferencia.Y, diferencia.X);
                    float giro = MathHelper.Clamp(MathHelper.WrapAngle(destino - angulo), -5f * deltaTime, 5f * deltaTime);
                    proyectil.Direccion = new Vector2(MathF.Cos(angulo + giro), MathF.Sin(angulo + giro));
                }
                float avance = Math.Min(proyectil.AlcanceRestante, 510f * deltaTime);
                proyectil.AlcanceRestante -= avance;
                while (avance > 0f)
                {
                    float paso = Math.Min(8f, avance);
                    avance -= paso;
                    proyectil.Posicion += proyectil.Direccion * paso;
                    Rectangle caja = new HitboxCircular(proyectil.Posicion, 6f).Caja;
                    if (ImpactaProyectil(caja, enemigos, paredes))
                    {
                        proyectil.AlcanceRestante = 0f;
                        break;
                    }
                }
                if (proyectil.AlcanceRestante <= 0f)
                    proyectiles.RemoveAt(i);
            }
        }

        private bool ImpactaProyectil(Rectangle caja, ArrayList enemigos, Rectangle[] paredes)
        {
            if (paredes != null)
                foreach (Rectangle pared in paredes)
                    if (caja.Intersects(pared))
                        return true;
            if (enemigos != null)
                foreach (object elemento in enemigos)
                    if (elemento is Enemigo enemigo && enemigo.EstaVivo && caja.Intersects(enemigo.CajaDaño))
                    {
                        Golpear(enemigo, DañoProyectil);
                        return true;
                    }
            return false;
        }

        private Enemigo BuscarObjetivo(Vector2 desde, Rectangle[] paredes)
        {
            Enemigo mejor = null;
            float distancia = 900f * 900f;
            if (enemigosActuales == null)
                return null;
            foreach (Enemigo enemigo in enemigosActuales)
            {
                float actual = Vector2.DistanceSquared(desde, enemigo.Posicion);
                if (!enemigo.EstaVivo || actual >= distancia)
                    continue;
                bool visible = true;
                for (int paso = 1; paso < 32 && visible; paso++)
                {
                    Vector2 punto = Vector2.Lerp(desde, enemigo.Posicion, paso / 32f);
                    foreach (Rectangle pared in paredes)
                        if (pared.Contains(punto))
                            visible = false;
                }
                if (visible)
                {
                    mejor = enemigo;
                    distancia = actual;
                }
            }
            return mejor;
        }

        private void DibujarProyectiles(SpriteBatch spriteBatch, Texture2D pixel)
        {
            foreach (Proyectil proyectil in proyectiles)
            {
                float angulo = MathF.Atan2(proyectil.Direccion.Y, proyectil.Direccion.X);
                if (imagenProyectil != null)
                {
                    int cuadro = (int)(proyectil.Tiempo / .07f) % 8;
                    var recorte = new Rectangle(cuadro * 96, 3 * 96, 96, 96);
                    spriteBatch.Draw(imagenProyectil, proyectil.Posicion, recorte, Color.White,
                        angulo, new Vector2(48), 1.2f, SpriteEffects.None, 0);
                }
                else
                {
                    spriteBatch.Draw(pixel, proyectil.Posicion, null, Color.LightBlue,
                        angulo, new Vector2(.5f), new Vector2(18, 7), SpriteEffects.None, 0);
                }
            }
        }

        public void Descansar()
        {
            Vida = VidaMaxima;
            Estamina = EstaminaMaxima;
            Frascos = 2;
            Fatigado = false;
            tiempoCuracion = 0;
            tiempoRodarRestante = 0;
            tiempoParryRestante = 0;
            tiempoAnimacionParry = 0;
            EstaAtacando = false;
            LimpiarProyectiles();
        }

        private bool Rodar(Vector2 movimiento)
        {
            if (EstaHaciendoParry || !GastarEstamina(CostoRodar))
                return false;

            Vector2 direccionElegida = movimiento == Vector2.Zero ? -direccionMirada : movimiento;
            filaActual = ObtenerFila(direccionElegida);
            direccionRodar = direccionElegida;
            EsquivasRealizadas++;
            tiempoRodarRestante = DuracionRodar;
            animacionActual = Animacion.Rodar;
            cuadroActual = 0;
            return true;
        }

        private void ActualizarRodar(Rectangle[] paredes, float deltaTime)
        {
            float tiempoPaso = Math.Min(deltaTime, tiempoRodarRestante);
            Vector2 desplazamiento = direccionRodar * Velocidad
                * ActualizacionesPorSegundo * MultiplicadorRodar * tiempoPaso;

            bool completo = Desplazar(desplazamiento, paredes);
            tiempoRodarRestante = completo
                ? Math.Max(0f, tiempoRodarRestante - tiempoPaso) : 0f;
            cuadroActual = CuadroDeProgreso(1f - tiempoRodarRestante / DuracionRodar, Columnas);
        }

        private void Parry()
        {
            if (EstaHaciendoParry || cooldownParryRestante > 0f || !GastarEstamina(14f))
                return;

            tiempoAnimacionParry = .55f;
            animacionActual = Animacion.Parry;
            cuadroActual = 0;
            filaActual = ObtenerFila(direccionMirada);
            tiempoParryRestante = DuracionParry;
            cooldownParryRestante = CooldownParry;
        }

        public bool RecibirDaño(int daño, Enemigo atacante)
        {
            if (atacante == null)
                throw new ArgumentNullException(nameof(atacante));

            return RecibirDaño(daño, atacante.Posicion, atacante);
        }

        public bool RecibirDaño(int daño, Vector2 origenDelAtaque, Enemigo atacante = null, bool desviable = true)
        {
            if (daño <= 0 || !EstaVivo || EstaRodando || EstaApareciendo)
                return false;

            if (EstaEnSectorDefensivo(origenDelAtaque))
            {
                if (EstaHaciendoParry && desviable)
                {
                    ParadasExitosas++;
                    atacante?.aturdir();
                    return false;
                }

                if (EstaCubriendo)
                {
                    if (GastarEstamina(Math.Max(10f, daño * 1.1f)))
                    {
                        BloqueosExitosos++;
                        return false;
                    }
                    Estamina = 0f;
                    Fatigado = true;
                    esperaRegeneracion = 0.65f;
                    EstaCubriendo = false;
                }
            }

            DañoRecibido += Math.Min(Vida, daño);
            Vida = Math.Max(0, Vida - daño);
            tiempoCuracion = 0f;
            destelloDaño = 0.15f;
            if (!EstaVivo)
            {
                EstaAtacando = false;
                EstaCubriendo = false;
                tiempoParryRestante = 0f;
                animacionActual = Animacion.Reposo;
                cuadroActual = 0;
            }

            return true;
        }

        private bool EstaEnSectorDefensivo(Vector2 origenDelAtaque)
        {
            Vector2 haciaOrigen = origenDelAtaque - Posicion;
            if (haciaOrigen.LengthSquared() <= 0.000001f)
                return false;

            float producto = Vector2.Dot(direccionMirada, Vector2.Normalize(haciaOrigen));
            return producto >= Coseno60Grados - 0.00001f;
        }

        private bool Desplazar(Vector2 desplazamiento, Rectangle[] paredes)
        {
            if (desplazamiento == Vector2.Zero)
                return true;

            int pasos = Math.Max(1, (int)Math.Ceiling(
                desplazamiento.Length() / PasoMaximoColision));
            Vector2 paso = desplazamiento / pasos;

            for (int i = 0; i < pasos; i++)
            {
                Hitbox.Centro = Posicion + paso;
                if (HayColision(paredes))
                {
                    Hitbox.Centro = Posicion;
                    return false;
                }

                Posicion = Hitbox.Centro;
            }

            return true;
        }

        private bool HayColision(Rectangle[] paredes)
        {
            if (paredes != null)
            {
                foreach (Rectangle pared in paredes)
                    if (Hitbox.IntersectaConRectangulo(pared))
                        return true;
            }

            if (enemigosActuales != null)
            {
                foreach (object elemento in enemigosActuales)
                {
                    if (elemento is Enemigo enemigo && enemigo.EstaVivo)
                    {
                        HitboxCircular cuerpoEnemigo = enemigo.Hitbox;
                        if (Hitbox.IntersectaConCirculo(cuerpoEnemigo)
                            && Vector2.DistanceSquared(Hitbox.Centro, cuerpoEnemigo.Centro)
                                <= Vector2.DistanceSquared(Posicion, cuerpoEnemigo.Centro))
                            return true;
                    }
                }
            }

            return false;
        }

        private void AnimarCiclo(Animacion animacion, Vector2 direccion, float deltaTime)
        {
            float duracion = SegundosPorCuadro * Columnas;
            tiempoCiclo = animacionActual == animacion ? (tiempoCiclo + deltaTime) % duracion : 0f;
            animacionActual = animacion;
            cuadroActual = CuadroDeProgreso(tiempoCiclo / duracion, Columnas);

            if (direccion != Vector2.Zero)
                filaActual = ObtenerFila(direccion);
        }

        private static int ObtenerFila(Vector2 direccion)
        {
            if (Math.Abs(direccion.X) >= Math.Abs(direccion.Y))
                return direccion.X < 0f ? 2 : 3;

            return direccion.Y < 0f ? 1 : 0;
        }

        private static int CuadroDeProgreso(float progreso, int cantidad)
        {
            return Math.Min(cantidad - 1, (int)(progreso * cantidad));
        }

        public void Draw(SpriteBatch spriteBatch, Texture2D pixel = null)
        {
            Texture2D textura = texturas[animacionActual];
            int ancho = textura.Width / Columnas;
            int alto = textura.Height / Filas;
            Rectangle recorte = new Rectangle(cuadroActual * ancho, filaActual * alto, ancho, alto);
            Vector2 centro = new Vector2(ancho / 2f, alto * 70f / 96f);
            float escala = TamañoDibujo / MathHelper.Max(ancho, alto);

            if (EstaApareciendo && aparicion != null)
            {
                int cuadro = tiempoAparicion < .16f ? 0 : Math.Min(7, 1 + (int)((tiempoAparicion - .16f) / .10f));
                spriteBatch.Draw(aparicion, Posicion, new Rectangle(cuadro * 96, 0, 96, 96),
                    Color.White, 0, new Vector2(48, 70), 1.5f, SpriteEffects.None, 0);
                return;
            }

            Color tinte = Color.White;
            if (destelloDaño > 0f) tinte = new Color(255, 128, 111);
            else if (EstaCurando) tinte = new Color(255, 207, 99);
            spriteBatch.Draw(textura, Posicion, recorte, tinte,
                0f, centro, escala, SpriteEffects.None, 0f);
            if (pixel != null)
                DibujarProyectiles(spriteBatch, pixel);
        }
    }
}
