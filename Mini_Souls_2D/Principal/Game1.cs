using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Data.Sqlite;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MySqlConnector;
using Mini_Souls_2D.Datos;

namespace Mini_Souls_2D.principal
{
    public class Game1 : Game
    {
        private const int Ancho = 1280, Alto = 720;
        private readonly GraphicsDeviceManager graphics;
        private SpriteBatch batch;
        private RenderTarget2D lienzo;
        private Texture2D pixel;
        private Principal nivel;
        private Menu menu;
        private Pantallas pantallas;
        private readonly IHistorialPartidas historial = HistorialMariaDb.DesdeEntorno();
        private IReadOnlyList<Partida> recientes = Array.Empty<Partida>();
        private EstadisticasGlobales globales;
        private VistaPantalla? vista = VistaPantalla.Inicio;
        private KeyboardState tecladoAnterior;
        private bool mago, falloLectura, falloGuardado;

        public Game1()
        {
            graphics = new GraphicsDeviceManager(this);
            Content.RootDirectory = "Content";
            IsMouseVisible = true;
            Window.Title = "Mini Souls 2D";
            graphics.HardwareModeSwitch = false;
            ConfigurarPantalla(true);
        }

        private void ConfigurarPantalla(bool completa)
        {
            var monitor = System.Windows.Forms.Screen.FromHandle(Window.Handle);
            graphics.IsFullScreen = completa;
            if (completa)
            {
                graphics.PreferredBackBufferWidth = monitor.Bounds.Width;
                graphics.PreferredBackBufferHeight = monitor.Bounds.Height;
            }
            else
            {
                var area = monitor.WorkingArea;
                float escala = Math.Min(1f, Math.Min((area.Width - 24f) / Ancho, (area.Height - 60f) / Alto));
                graphics.PreferredBackBufferWidth = (int)(Ancho * escala);
                graphics.PreferredBackBufferHeight = (int)(Alto * escala);
            }
        }

        protected override void LoadContent()
        {
            var ventana = System.Windows.Forms.Form.FromHandle(Window.Handle) as System.Windows.Forms.Form;
            if (ventana != null)
                ventana.Icon = new System.Drawing.Icon(typeof(Game1), "Icon.ico");
            batch = new SpriteBatch(GraphicsDevice);
            lienzo = new RenderTarget2D(GraphicsDevice, Ancho, Alto);
            pixel = new Texture2D(GraphicsDevice, 1, 1);
            pixel.SetData(new[] { Color.White });
            var interfaz = Content.Load<SpriteFont>("Interfaz");
            var titulo = Content.Load<SpriteFont>("Titulo");
            menu = new Menu(Content.Load<Texture2D>("menu_animado"), pixel);
            pantallas = new Pantallas(interfaz, titulo, pixel, menu, Content);
            nivel = new Principal(Content, pixel, interfaz, titulo);
            LeerHistorial();
        }

        private static bool ErrorDeDatos(Exception ex) =>
            ex is SqliteException or MySqlException or IOException or UnauthorizedAccessException or FormatException
                or InvalidCastException or ArgumentException;

        private void LeerHistorial()
        {
            try
            {
                globales = historial.ObtenerEstadisticas();
                recientes = historial.ObtenerHistorial(7);
                falloLectura = false;
            }
            catch (Exception ex) when (ErrorDeDatos(ex))
            {
                falloLectura = true;
            }
        }

        private void GuardarResultado()
        {
            try
            {
                historial.Guardar(nivel.Resultado);
                falloGuardado = false;
            }
            catch (Exception ex) when (ErrorDeDatos(ex))
            {
                falloGuardado = true;
            }
        }

        protected override void Update(GameTime tiempo)
        {
            var teclado = Keyboard.GetState();
            if (!IsActive)
            {
                if (!vista.HasValue) vista = VistaPantalla.Pausa;
                tecladoAnterior = teclado;
                base.Update(tiempo);
                return;
            }

            if (teclado.IsKeyDown(Keys.F11) && tecladoAnterior.IsKeyUp(Keys.F11))
            {
                ConfigurarPantalla(!graphics.IsFullScreen);
                graphics.ApplyChanges();
            }
            MouseState original = Mouse.GetState();
            Rectangle destino = DestinoLienzo();
            var mouse = new MouseState((original.X - destino.X) * Ancho / destino.Width,
                (original.Y - destino.Y) * Alto / destino.Height, original.ScrollWheelValue,
                original.LeftButton, original.MiddleButton, original.RightButton,
                original.XButton1, original.XButton2);
            bool Pulsada(Keys tecla) => teclado.IsKeyDown(tecla) && tecladoAnterior.IsKeyUp(tecla);

            if (vista.HasValue)
            {
                Ejecutar(pantallas.Update(vista.Value, tiempo, teclado, mouse, falloGuardado));
            }
            else if (Pulsada(Keys.Escape))
            {
                vista = VistaPantalla.Pausa;
            }
            else
            {
                nivel.Update(tiempo, teclado, mouse, Pulsada(Keys.E));
                if (nivel.Resultado != null)
                {
                    vista = VistaPantalla.Resultado;
                    GuardarResultado();
                }
            }
            tecladoAnterior = teclado;
            base.Update(tiempo);
        }

        private void Ejecutar(AccionPantalla accion)
        {
            switch (accion)
            {
                case AccionPantalla.ElegirClase:
                    vista = VistaPantalla.Clases;
                    break;
                case AccionPantalla.VerHistorial:
                    LeerHistorial();
                    vista = VistaPantalla.Historial;
                    break;
                case AccionPantalla.VolverInicio:
                    LeerHistorial();
                    vista = VistaPantalla.Inicio;
                    break;
                case AccionPantalla.Caballero:
                case AccionPantalla.Mago:
                    mago = accion == AccionPantalla.Mago;
                    Iniciar();
                    break;
                case AccionPantalla.Reintentar:
                    Iniciar(reintentar: !nivel.Resultado.Victoria);
                    break;
                case AccionPantalla.Continuar:
                    vista = null;
                    break;
                case AccionPantalla.Guardar:
                    GuardarResultado();
                    break;
                case AccionPantalla.Salir:
                    Exit();
                    break;
            }
        }

        private void Iniciar(bool reintentar = false)
        {
            nivel.Iniciar(mago, reintentar);
            falloGuardado = false;
            vista = null;
        }

        private Rectangle DestinoLienzo()
        {
            var datos = GraphicsDevice.PresentationParameters;
            int ancho = datos.BackBufferWidth, alto = datos.BackBufferHeight;
            float escala = Math.Min(ancho / (float)Ancho, alto / (float)Alto);
            int w = Math.Max(1, (int)Math.Round(Ancho * escala));
            int h = Math.Max(1, (int)Math.Round(Alto * escala));
            return new Rectangle((ancho - w) / 2, (alto - h) / 2, w, h);
        }

        protected override void Draw(GameTime tiempo)
        {
            GraphicsDevice.SetRenderTarget(lienzo);
            GraphicsDevice.Clear(Color.Black);
            if (!vista.HasValue || vista is VistaPantalla.Pausa or VistaPantalla.Resultado)
                nivel.Draw(batch);
            if (vista.HasValue)
                pantallas.Draw(vista.Value, batch, globales, recientes, nivel.Resultado, falloGuardado, falloLectura, historial.Origen);
            GraphicsDevice.SetRenderTarget(null);
            GraphicsDevice.Clear(Color.Black);
            batch.Begin(samplerState: SamplerState.LinearClamp);
            batch.Draw(lienzo, DestinoLienzo(), Color.White);
            batch.End();
            base.Draw(tiempo);
        }

        protected override void UnloadContent()
        {
            pixel?.Dispose();
            lienzo?.Dispose();
            batch?.Dispose();
            base.UnloadContent();
        }
    }
}
