using CelShadeBuddy;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using RenderBuddy;

namespace CelShadeBuddyExample
{
    /// <summary>
    /// Two fighters in front of a background picture, lit from the direction of the mouse.
    /// A changes the preset, Space turns the effect on and off, Escape quits.
    /// </summary>
    public class Game1 : Game
    {
        readonly GraphicsDeviceManager graphics;
        readonly CelShade celShade;
        readonly Renderer renderer;
        readonly DirectionLight light = new DirectionLight(Vector3.UnitZ, Color.White);

        SpriteBatch spriteBatch;
        Texture2D background;
        TextureInfo whiteFighter;
        TextureInfo redFighter;

        KeyboardState prevKeyboard;
        int presetIndex = 0;
        bool effectOn = true;

        public Game1()
        {
            graphics = new GraphicsDeviceManager(this)
            {
                GraphicsProfile = GraphicsProfile.HiDef
            };
            Content.RootDirectory = "Content";
            IsMouseVisible = true;

            //This has to be created here, before the graphics device exists.
            celShade = new CelShade(graphics);

            //The renderer's ambient color is 0.35, which matches AmbientLevel in the presets.
            //Swap its default light for ours.
            //renderer = new Renderer(this, Content);
            //renderer.ClearLights();
            //renderer.DirectionLights.Add(light);

            renderer = new Renderer(this, Content);
            renderer.AmbientColor = new Color(.3f, .3f, .3f);
            renderer.ClearLights();
            renderer.AddDirectionalLight(new Vector3(0f, 1f, .1f), new Color(.2f, 0f, .3f));
            renderer.AddDirectionalLight(new Vector3(-.5f, -1f, -.1f), new Color(1f, .7f, 0f, 0.75f));
            renderer.AddDirectionalLight(new Vector3(.5f, -1f, .6f), new Color(1f, 1f, .75f));
        }

        protected override void Initialize()
        {
            //This calls LoadContent, which has to happen before the first Resize.
            base.Initialize();

            Window.AllowUserResizing = true;
            Window.ClientSizeChanged += (_, _) =>
            {
                graphics.PreferredBackBufferWidth = Window.ClientBounds.Width;
                graphics.PreferredBackBufferHeight = Window.ClientBounds.Height;
                graphics.ApplyChanges();
                celShade.Resize();
            };

            ShowPreset();
        }

        protected override void LoadContent()
        {
            spriteBatch = new SpriteBatch(GraphicsDevice);
            celShade.LoadContent(spriteBatch, Content, GraphicsDevice);
            renderer.LoadContent(GraphicsDevice);

            background = Content.Load<Texture2D>("Braid_screenshot8");
            whiteFighter = FighterArt.Create(GraphicsDevice, Color.White, Color.Navy);

            //Not quite black, because pure black looks the same in any light.
            redFighter = FighterArt.Create(GraphicsDevice, Color.Red, new Color(32, 32, 36));
        }

        protected override void UnloadContent()
        {
            celShade.Dispose();
            renderer.Dispose();
        }

        protected override void Update(GameTime gameTime)
        {
            var keyboard = Keyboard.GetState();

            if (keyboard.IsKeyDown(Keys.Escape))
            {
                Exit();
            }

            if (WasPressed(keyboard, Keys.A))
            {
                presetIndex = (presetIndex + 1) % CelShadeSettings.PresetSettings.Length;
                ShowPreset();
            }

            if (WasPressed(keyboard, Keys.Space))
            {
                effectOn = !effectOn;
                ShowPreset();
            }

            prevKeyboard = keyboard;
            AimLightFrom(Mouse.GetState().Position.ToVector2());

            base.Update(gameTime);
        }

        bool WasPressed(KeyboardState keyboard, Keys key)
        {
            return keyboard.IsKeyDown(key) && prevKeyboard.IsKeyUp(key);
        }

        void ShowPreset()
        {
            celShade.Settings = CelShadeSettings.PresetSettings[presetIndex];
            Window.Title = effectOn ? celShade.Settings.Name : "Off";
        }

        /// <summary>
        /// Shine the light from a spot in the window, as if it hung in front of the fighters.
        /// </summary>
        void AimLightFrom(Vector2 position)
        {
            var size = GraphicsDevice.Viewport.Bounds.Size.ToVector2();
            var fromCenter = position - size / 2f;
            light.Direction = Vector3.Normalize(new Vector3(fromCenter, size.Y / 2f));
        }

        protected override void Draw(GameTime gameTime)
        {
            var screen = GraphicsDevice.Viewport.Bounds;

            //The background isn't cel shaded, so draw it first, the normal way.
            spriteBatch.Begin();
            spriteBatch.Draw(background, screen, Color.White);
            spriteBatch.End();

            //Two overlapping fighters, standing near the bottom of the window.
            var feet = new Vector2(screen.Center.X, screen.Bottom - 20);
            DrawFighter(whiteFighter, feet + new Vector2(-165, -FighterArt.Height), gameTime);
            DrawFighter(redFighter, feet + new Vector2(-35, -FighterArt.Height), gameTime);

            base.Draw(gameTime);
        }

        /// <summary>
        /// Running all three steps for each fighter gives each one its own outline.
        /// </summary>
        void DrawFighter(TextureInfo fighter, Vector2 position, GameTime gameTime)
        {
            if (!effectOn)
            {
                DrawLit(fighter, position);
                return;
            }

            celShade.BeginDraw();
            DrawLit(fighter, position);

            celShade.BeginUnlit();
            DrawUnlit(fighter, position);

            celShade.Draw(gameTime);
        }

        void DrawLit(TextureInfo fighter, Vector2 position)
        {
            renderer.SpriteBatchBegin(BlendState.AlphaBlend, Matrix.Identity);
            renderer.Draw(fighter, position, Color.White, Color.White, 0f, false, 1f, 0f);
            renderer.SpriteBatchEnd();
        }

        /// <summary>
        /// Draw a fighter's plain paint colors: white ambient light and no other lights.
        /// </summary>
        void DrawUnlit(TextureInfo fighter, Vector2 position)
        {
            //ClearLights empties the renderer's own lists, so copy them first.
            var ambientColor = renderer.AmbientColor;
            var directionLights = renderer.DirectionLights.ToArray();
            var pointLights = renderer.PointLights.ToArray();

            renderer.ClearLights();
            renderer.AmbientColor = Color.White;

            DrawLit(fighter, position);

            renderer.AmbientColor = ambientColor;
            renderer.DirectionLights.AddRange(directionLights);
            renderer.PointLights.AddRange(pointLights);
        }
    }
}
