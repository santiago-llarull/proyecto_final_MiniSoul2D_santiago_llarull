using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Mini_Souls_2D.herramientas;
using Mini_Souls_2D.personaje;

namespace Mini_Souls_2D.Enemigos;

public sealed class ColosoDeLaCeniza : Enemigo
{
    private enum Estado { Perseguir, Anticipar, Golpear, Recuperar, Aturdido, Caer }
    private enum Patron { Barrido, Martillazo, Salto }

    private const float Radio = 51f;
    private const float AlcanceBarrido = 160f;
    private const float AperturaBarrido = 1.25f;
    private const float RadioMartillo = 77f;
    private const float RadioAterrizaje = 130f;
    private const float DuracionCaida = 1.25f;
    private const int Columnas = 4;
    private const int Filas = 4;
    private static readonly int[] BordesColumnas = { 0, 326, 627, 940, 1254 };
    private readonly Texture2D sprites;
    private readonly Texture2D pixel;
    private Estado estado;
    private Patron patron;
    private Personaje objetivo;
    private Rectangle[] paredes;
    private Vector2 direccion = Vector2.UnitY;
    private Vector2 origen, marca;
    private float tiempo, paso, iluminado, onda;
    private int turno;
    private bool impacto, caminando, mirandoIzquierda;

    private float AlturaSalto => estado == Estado.Golpear && patron == Patron.Salto
        ? MathF.Sin(MathHelper.Clamp(tiempo / DuracionGolpe, 0, 1) * MathF.PI) * 106f : 0f;
    protected override int AlturaBarra => 156 + (int)AlturaSalto;
    public const int VidaInicial = 220;
    public bool DerrotaAnimada => estado == Estado.Caer && tiempo >= DuracionCaida;
    public Action AlImpactar { get; set; }
    public override HitboxCircular Hitbox => new(Posicion, Radio);
    public string Aviso => estado switch
    {
        Estado.Anticipar or Estado.Golpear => patron switch
        {
            Patron.Barrido => "Barrido del martillo",
            Patron.Martillazo => "Golpe vertical",
            _ => "Salto aplastante"
        },
        Estado.Recuperar => "Guardia abierta",
        Estado.Aturdido => "Aturdido",
        _ => ""
    };

    private bool Furioso => vida <= VidaInicial / 2;
    private float Preparacion => (patron switch
    {
        Patron.Barrido => 0.74f,
        Patron.Martillazo => 0.92f,
        _ => 0.82f
    }) * (Furioso ? 0.90f : 1f);
    private float DuracionGolpe => patron == Patron.Salto ? 0.64f : 0.32f;
    private float DuracionRecuperacion => patron == Patron.Barrido ? 0.88f : 1.18f;
    private float RadioAtaque => patron switch
    {
        Patron.Barrido => AlcanceBarrido,
        Patron.Martillazo => RadioMartillo,
        _ => RadioAterrizaje
    };

    public ColosoDeLaCeniza(Texture2D sprites, Texture2D pixel, Vector2 inicio)
    {
        this.sprites = sprites;
        this.pixel = pixel;
        Posicion = inicio;
        VidaMaxima = VidaInicial;
        vida = VidaMaxima;
        daño = 99;
        EstaVivo = true;
    }

    public override void Update(Personaje jugador, Rectangle[] limites, GameTime gameTime)
    {
        paso = (float)gameTime.ElapsedGameTime.TotalSeconds;
        tiempo += paso;
        onda = Math.Max(0f, onda - paso);
        iluminado = Math.Max(0f, iluminado - paso);
        if (!EstaVivo || !jugador.EstaVivo)
            return;

        objetivo = jugador;
        paredes = limites ?? Array.Empty<Rectangle>();
        switch (estado)
        {
            case Estado.Perseguir:
                moverse();
                atacar();
                break;
            case Estado.Anticipar:
                if (tiempo >= Preparacion)
                    Cambiar(Estado.Golpear);
                break;
            case Estado.Golpear:
                ResolverGolpe();
                break;
            case Estado.Recuperar:
                if (tiempo >= DuracionRecuperacion)
                    Cambiar(Estado.Perseguir);
                break;
            case Estado.Aturdido:
                if (tiempo >= 1.44f)
                    Cambiar(Estado.Perseguir);
                break;
        }
    }

    public override void moverse()
    {
        if (estado != Estado.Perseguir || objetivo == null)
            return;
        Vector2 diferencia = objetivo.Posicion - Posicion;
        float distancia = diferencia.Length();
        if (distancia > .01f)
            direccion = diferencia / distancia;
        if (Math.Abs(direccion.X) > .18f)
            mirandoIzquierda = direccion.X < 0;
        Vector2 anterior = Posicion;
        if (distancia > 111f)
            Posicion = Avanzar(Posicion, direccion, Math.Min(distancia - 111f, (Furioso ? 160f : 126f) * paso), true);
        caminando = Posicion != anterior;
    }

    public override void atacar()
    {
        if (estado != Estado.Perseguir || objetivo == null || tiempo < .33f)
            return;
        float distancia = Vector2.Distance(Posicion, objetivo.Posicion);
        if (distancia > 172f && tiempo < 1.13f)
            return;
        int siguiente = turno++ % 3;
        patron = siguiente == 2 || distancia > 194f ? Patron.Salto
            : siguiente == 0 ? Patron.Barrido : Patron.Martillazo;
        origen = Posicion;
        marca = patron switch
        {
            Patron.Salto => Avanzar(origen, direccion, MathHelper.Clamp(distancia - 48f, 0, 294f), false),
            Patron.Martillazo => origen + direccion * 116f,
            _ => origen
        };
        impacto = false;
        Cambiar(Estado.Anticipar);
    }

    private void ResolverGolpe()
    {
        if (patron == Patron.Salto)
            Posicion = Vector2.Lerp(origen, marca, MathHelper.Clamp(tiempo / DuracionGolpe, 0, 1));

        float instante = patron == Patron.Salto ? DuracionGolpe : .16f;
        if (!impacto && tiempo >= instante)
        {
            impacto = true;
            onda = .56f;
            AlImpactar?.Invoke();
            float radio = RadioAtaque;
            Vector2 diferencia = objetivo.Posicion - marca;
            float radioTotal = radio + objetivo.Hitbox.Radio;
            bool cerca = diferencia.LengthSquared() < radioTotal * radioTotal;
            bool angulo = patron != Patron.Barrido || diferencia.LengthSquared() < 1
                || Vector2.Dot(Vector2.Normalize(diferencia), direccion) >= MathF.Cos(AperturaBarrido);
            var caja = new HitboxCircular(marca, radio).Caja;
            if (cerca && angulo && caja.Intersects(objetivo.CajaDaño))
            {
                int fuerza = patron switch { Patron.Barrido => daño, Patron.Martillazo => daño + 9, _ => daño + 13 };
                objetivo.RecibirDaño(fuerza, patron == Patron.Salto ? marca : origen, this,
                    desviable: patron == Patron.Barrido);
            }
        }
        if (estado == Estado.Golpear && tiempo >= DuracionGolpe)
            Cambiar(Estado.Recuperar);
    }

    private Vector2 Avanzar(Vector2 inicio, Vector2 rumbo, float distancia, bool respetarJugador)
    {
        while (distancia > 0)
        {
            float tramo = Math.Min(7f, distancia);
            var siguiente = inicio + rumbo * tramo;
            var cuerpo = new HitboxCircular(siguiente, Radio);
            foreach (var pared in paredes)
                if (cuerpo.IntersectaConRectangulo(pared))
                    return inicio;
            if (respetarJugador && cuerpo.IntersectaConCirculo(objetivo.Hitbox)
                && Vector2.DistanceSquared(siguiente, objetivo.Posicion) <= Vector2.DistanceSquared(inicio, objetivo.Posicion))
                return inicio;
            inicio = siguiente;
            distancia -= tramo;
        }
        return inicio;
    }

    public override void RecibirDaño(int cantidad)
    {
        if (!EstaVivo || cantidad <= 0 || (estado == Estado.Golpear && patron == Patron.Salto && !impacto))
            return;

        long puntos = (long)cantidad * (estado == Estado.Aturdido ? 2 : 1);
        vida = (int)Math.Max(0, vida - puntos);
        iluminado = .14f;
        if (vida == 0)
        {
            EstaVivo = false;
            Cambiar(Estado.Caer);
        }
    }

    public override void aturdir()
    {
        if (EstaVivo)
            Cambiar(Estado.Aturdido);
    }

    private void Cambiar(Estado nuevo)
    {
        estado = nuevo;
        tiempo = 0f;
        caminando = false;
    }

    public void DibujarSuelo(SpriteBatch batch)
    {
        if (pixel == null)
            return;

        if (estado is Estado.Anticipar or Estado.Golpear)
        {
            float progreso = estado == Estado.Anticipar ? MathHelper.Clamp(tiempo / Preparacion, 0, 1) : 1;
            Color borde = Color.Lerp(new Color(173, 92, 44), new Color(255, 195, 101), progreso);
            float inicio = 0f;
            float fin = MathF.Tau;
            if (patron == Patron.Barrido)
            {
                float angulo = MathF.Atan2(direccion.Y, direccion.X);
                inicio = angulo - AperturaBarrido;
                fin = angulo + AperturaBarrido;
                DibujarLinea(batch, marca, marca + Rumbo(inicio) * AlcanceBarrido, borde, 2f);
                DibujarLinea(batch, marca, marca + Rumbo(fin) * AlcanceBarrido, borde, 2f);
            }
            DibujarArco(batch, marca, RadioAtaque, inicio, fin, borde, 3f);
            DibujarArco(batch, marca, RadioAtaque * progreso, inicio, fin, borde * .5f, 2f);
        }
        if (onda > 0 && patron != Patron.Barrido)
        {
            float viaje = 1 - onda / .56f;
            var color = new Color(254, 153, 76) * (1 - viaje);
            DibujarArco(batch, marca, 18 + viaje * 150, 0, MathF.Tau, color, 5 - 3 * viaje);
        }
    }

    private void DibujarArco(SpriteBatch batch, Vector2 centro, float radio, float inicio, float fin, Color color, float ancho)
    {
        int segmentos = (int)MathF.Ceiling((fin - inicio) * 8f);
        Vector2 anterior = centro + Rumbo(inicio) * radio;
        for (int tramo = 1; tramo <= segmentos; tramo++)
        {
            float angulo = MathHelper.Lerp(inicio, fin, (float)tramo / segmentos);
            Vector2 siguiente = centro + Rumbo(angulo) * radio;
            DibujarLinea(batch, anterior, siguiente, color, ancho);
            anterior = siguiente;
        }
    }

    private void DibujarLinea(SpriteBatch batch, Vector2 inicio, Vector2 fin, Color color, float ancho)
    {
        Vector2 viaje = fin - inicio;
        batch.Draw(pixel, inicio, null, color, MathF.Atan2(viaje.Y, viaje.X), new Vector2(0, .5f),
            new Vector2(viaje.Length() + .7f, ancho), SpriteEffects.None, 0);
    }

    private static Vector2 Rumbo(float angulo) => new(MathF.Cos(angulo), MathF.Sin(angulo));

    private (int fila, int columna) Fotograma()
    {
        int filaAtaque = (int)patron + 1;
        return estado switch
        {
            Estado.Perseguir => (0, caminando ? (int)(tiempo * 8f) % Columnas : 0),
            Estado.Anticipar => (filaAtaque, patron == Patron.Salto || tiempo < Preparacion * .4f ? 0 : 1),
            Estado.Golpear => (filaAtaque, patron == Patron.Salto ? 1 : impacto ? 3 : 2),
            Estado.Recuperar when tiempo < DuracionRecuperacion * .7f => (filaAtaque, patron == Patron.Salto ? 2 : 3),
            Estado.Aturdido => (3, 2),
            Estado.Caer => (3, tiempo < .16f ? 2 : 3),
            _ => (0, 0)
        };
    }

    public override void Draw(SpriteBatch batch)
    {
        if (sprites == null || DerrotaAnimada)
            return;

        var (fila, columna) = Fotograma();
        int x = BordesColumnas[columna];
        int y = fila * sprites.Height / Filas;
        int ancho = BordesColumnas[columna + 1] - x;
        int alto = (fila + 1) * sprites.Height / Filas - y;
        var recorte = new Rectangle(x, y, ancho, alto);
        var centro = new Vector2(ancho * .5f, alto * .65f);
        float opacidad = estado == Estado.Caer ? MathHelper.Clamp((DuracionCaida - tiempo) / .5f, 0, 1) : 1f;
        Color tinte = iluminado > 0 ? new Color(255, 167, 134) :
            estado == Estado.Aturdido ? new Color(167, 193, 205) : Color.White;
        batch.Draw(sprites, Posicion - new Vector2(0, AlturaSalto), recorte, tinte * opacidad, 0, centro,
            234f / alto, mirandoIzquierda ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
    }
}
