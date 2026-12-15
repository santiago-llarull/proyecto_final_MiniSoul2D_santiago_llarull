using System;
using System.Collections;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Mini_Souls_2D.Datos;
using Mini_Souls_2D.Enemigos;
using Mini_Souls_2D.herramientas;
using Mini_Souls_2D.personaje;

namespace Mini_Souls_2D.principal
{
    public class Principal
    {
        private readonly ContentManager content;
        private readonly Texture2D pixel;
        private readonly InterfazCombate hud;
        private readonly Camara2D camara = new Camara2D();
        private readonly Dictionary<Zona, Escenario> mapas = new Dictionary<Zona, Escenario>();
        private readonly Dictionary<Zona, ArrayList> grupos = new Dictionary<Zona, ArrayList>();
        private ArrayList enemigos = new ArrayList();
        private Personaje jugador;
        private ColosoDeLaCeniza jefeActual;
        private Zona puntoDeControl = Zona.Pasillo;
        private bool mago;
        private TimeSpan tiempoCombate;
        private double reloj;
        private float avisoZona, avisoDaño, sacudida, avisoRestante;
        private string mensaje = "";
        private int ataques, bloqueos, evasiones;
        private Escenario Mapa => mapas[ZonaActual];

        public Zona ZonaActual { get; private set; }
        public Partida Resultado { get; private set; }

        public Principal(ContentManager content, Texture2D pixel, SpriteFont interfaz, SpriteFont titulo)
        {
            this.content = content;
            this.pixel = pixel;
            hud = new InterfazCombate(interfaz, titulo, pixel, Textura("barras_vida_atlas"), Textura("relleno_vida"));
            mapas.Add(Zona.Pasillo, new Escenario(Textura("05_pasillo_arquero"), Zona.Pasillo));
            mapas.Add(Zona.Patio, new Escenario(Textura("02_patio_primera_hoguera"), Zona.Patio));
            mapas.Add(Zona.Arena, new Escenario(Textura("03_sala_demonio"), Zona.Arena));
        }

        private Texture2D Textura(string nombre)
        {
            return content.Load<Texture2D>(nombre);
        }

        public void Iniciar(bool mago, bool reintentar = false)
        {
            this.mago = mago;
            if (!reintentar)
                puntoDeControl = Zona.Pasillo;
            ZonaActual = puntoDeControl;
            string prefijo = mago ? "hechicero_" : "";
            jugador = new Personaje(Textura(prefijo + "reposo"), Textura(prefijo + "caminar"),
                Textura(prefijo + "ataque"), Textura(prefijo + "ataque_avance"),
                Textura(prefijo + "guardia"), Textura(prefijo + "guardia_avance"),
                Textura(prefijo + "rodar"), Mapa.Inicio, aDistancia: mago,
                parry: Textura(prefijo + "parry"),
                aparicion: Textura(mago ? "hechicero_aparicion" : "caballero_aparicion"),
                proyectil: Textura("proyectil_azul"));
            grupos.Clear();
            Resultado = null;
            ataques = bloqueos = evasiones = 0;
            tiempoCombate = TimeSpan.Zero;
            reloj = avisoDaño = sacudida = 0;
            mensaje = "";
            avisoRestante = 0;
            AbrirZona(ZonaActual, Mapa.Inicio);
            ActualizarCamara();
        }

        private ArrayList CrearEnemigos(Escenario mapa)
        {
            var lista = new ArrayList();
            foreach (Vector2 posicion in mapa.Enemigos)
                lista.Add(new NoMuerto(Textura("hueco_caminar"), Textura("hueco_ataque"),
                    Textura("hueco_ataque_avance"), Textura("hueco_aturdido"), posicion));
            if (mapa.Zona == Zona.Arena)
            {
                var jefe = new ColosoDeLaCeniza(Textura("coloso_animado"), pixel, mapa.Punto(535, 490));
                jefe.AlImpactar = ImpactoJefe;
                lista.Add(jefe);
            }
            return lista;
        }

        private void ImpactoJefe()
        {
            sacudida = .26f;
        }

        private void AbrirZona(Zona zona, Vector2 posicion)
        {
            ZonaActual = zona;
            jugador.Posicion = posicion;
            jugador.Hitbox.Centro = posicion;
            jugador.LimpiarProyectiles();
            if (!grupos.ContainsKey(zona))
                grupos[zona] = CrearEnemigos(Mapa);
            enemigos = grupos[zona];
            jefeActual = zona == Zona.Arena ? (ColosoDeLaCeniza)enemigos[0] : null;
            avisoZona = 1.8f;
        }

        public void Update(GameTime tiempo, KeyboardState teclado, MouseState mouse, bool interactuar)
        {
            if (Resultado != null)
                return;
            float paso = (float)tiempo.ElapsedGameTime.TotalSeconds;
            reloj += paso;
            avisoZona = Math.Max(0, avisoZona - paso);
            avisoDaño = Math.Max(0, avisoDaño - paso);
            sacudida = Math.Max(0, sacudida - paso);
            avisoRestante = Math.Max(0, avisoRestante - paso);
            int antesAtaques = jugador.AtaquesRealizados;
            int antesEsquivas = jugador.EsquivasRealizadas;
            int antesBloqueos = jugador.BloqueosExitosos + jugador.ParadasExitosas;
            int antesDaño = jugador.DañoRecibido;
            bool enCombate = false;
            foreach (Enemigo enemigo in enemigos)
                if (enemigo.EstaVivo && Vector2.DistanceSquared(jugador.Posicion, enemigo.Posicion) < 500 * 500)
                    enCombate = true;
            PasoEntreZonas pasoElegido = interactuar ? PasoDisponible() : null;
            bool usarHoguera = interactuar && CercaDeHoguera();
            jugador.Update(Mapa.Paredes, enemigos, camara.Transformacion, tiempo, teclado, mouse);
            if (!jugador.EstaApareciendo)
            {
                foreach (Enemigo enemigo in enemigos)
                {
                    enemigo.Update(jugador, Mapa.Paredes, tiempo);
                }
                SepararEnemigos();
                if (enCombate)
                {
                    tiempoCombate += tiempo.ElapsedGameTime;
                    ataques += jugador.AtaquesRealizados - antesAtaques;
                    evasiones += jugador.EsquivasRealizadas - antesEsquivas;
                    bloqueos += jugador.BloqueosExitosos + jugador.ParadasExitosas - antesBloqueos;
                }
            }
            if (jugador.DañoRecibido > antesDaño)
            {
                avisoDaño = .24f;
            }
            if (!jugador.EstaVivo)
                Finalizar(false);
            else if (jefeActual != null && !jefeActual.EstaVivo)
            {
                if (jefeActual.DerrotaAnimada)
                    Finalizar(true);
            }
            else if (interactuar && !jugador.EstaApareciendo)
                Interactuar(pasoElegido, usarHoguera);
            ActualizarCamara();
        }

        private void SepararEnemigos()
        {
            for (int i = 0; i < enemigos.Count; i++)
                for (int j = i + 1; j < enemigos.Count; j++)
                {
                    var primero = (Enemigo)enemigos[i];
                    var segundo = (Enemigo)enemigos[j];
                    if (!primero.EstaVivo || !segundo.EstaVivo || primero is ColosoDeLaCeniza || segundo is ColosoDeLaCeniza)
                        continue;
                    Vector2 diferencia = segundo.Posicion - primero.Posicion;
                    float distancia = diferencia.Length();
                    if (distancia >= 42 || distancia < .01f)
                        continue;
                    Vector2 destino = segundo.Posicion + diferencia / distancia * (42 - distancia);
                    var cuerpo = new HitboxCircular(destino, 21);
                    bool libre = true;
                    foreach (Rectangle pared in Mapa.Paredes)
                        if (cuerpo.IntersectaConRectangulo(pared))
                            libre = false;
                    if (libre)
                        segundo.Posicion = destino;
                }
        }

        private PasoEntreZonas PasoDisponible()
        {
            foreach (PasoEntreZonas paso in Mapa.Pasos)
            {
                if (paso.Area != Rectangle.Empty)
                {
                    if (paso.Area.Contains(jugador.Posicion.ToPoint()))
                        return paso;
                }
                else if (Vector2.DistanceSquared(jugador.Posicion, paso.Posicion) <= 80 * 80)
                    return paso;
            }
            return null;
        }

        private void Interactuar(PasoEntreZonas paso, bool usarHoguera)
        {
            if (usarHoguera)
                Descansar();
            else if (paso != null)
            {
                Escenario destino = mapas[paso.Destino];
                AbrirZona(paso.Destino, destino.Punto(paso.Entrada.X, paso.Entrada.Y));
            }
        }

        private bool CercaDeHoguera()
        {
            return Mapa.Hoguera != Vector2.Zero && Vector2.Distance(jugador.Posicion, Mapa.Hoguera) < 95;
        }

        private void Descansar()
        {
            puntoDeControl = ZonaActual;
            grupos.Clear();
            jugador.Descansar();
            AbrirZona(ZonaActual, Mapa.Inicio);
            mensaje = "Hoguera activada · Vida y Estus recuperados";
            avisoRestante = 4;
        }

        private string Indicacion()
        {
            if (!jugador.EstaVivo || jugador.EstaApareciendo || (jefeActual != null && !jefeActual.EstaVivo))
                return "";
            if (avisoRestante > 0)
                return mensaje;
            if (CercaDeHoguera())
                return "[E] Descansar en la hoguera";
            PasoEntreZonas paso = PasoDisponible();
            return paso == null ? "" : "[E] " + paso.Texto;
        }

        private void Finalizar(bool victoria)
        {
            Resultado = new Partida(Guid.NewGuid(), DateTimeOffset.UtcNow, victoria, tiempoCombate,
                jugador.DañoInfligido, jugador.DañoRecibido, ataques, bloqueos, evasiones, mago ? "mago" : "caballero");
        }

        private void ActualizarCamara()
        {
            var vibracion = new Vector2((float)Math.Sin(reloj * 90), (float)Math.Cos(reloj * 76)) * (sacudida * 29);
            camara.Actualizar(jugador.Posicion + vibracion, 1280, 720, Mapa.Ancho, Mapa.Alto);
        }

        public void Draw(SpriteBatch batch)
        {
            batch.Begin(transformMatrix: camara.Transformacion, samplerState: SamplerState.PointClamp);
            Mapa.Draw(batch);
            foreach (Enemigo enemigo in enemigos)
                if (enemigo is ColosoDeLaCeniza jefe)
                    jefe.DibujarSuelo(batch);
            foreach (Enemigo enemigo in enemigos)
                if (enemigo.Posicion.Y < jugador.Posicion.Y)
                    enemigo.Draw(batch);
            jugador.Draw(batch, pixel);
            foreach (Enemigo enemigo in enemigos)
                if (enemigo.Posicion.Y >= jugador.Posicion.Y)
                    enemigo.Draw(batch);
            foreach (Enemigo enemigo in enemigos)
                if (enemigo.EstaVivo)
                    enemigo.DibujarVida(batch, pixel);
            batch.End();
            batch.Begin(samplerState: SamplerState.PointClamp);
            hud.Draw(batch, jugador, jefeActual, avisoZona, avisoDaño,
                Mapa.Nombre, Indicacion(), ContarEnemigos());
            batch.End();
        }

        private int ContarEnemigos()
        {
            int cantidad = 0;
            foreach (Enemigo enemigo in enemigos)
                if (enemigo.EstaVivo)
                    cantidad++;
            return cantidad;
        }
    }
}
