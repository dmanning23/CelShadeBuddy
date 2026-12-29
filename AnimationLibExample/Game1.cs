using CelShadeBuddy;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using RenderBuddy;
using AnimationLib;
using DrawListBuddy;
using FontBuddyLib;
using GameTimer;
using HadoukInput;
using ResolutionBuddy;
using System.Collections.Generic;
using FilenameBuddy;
using CollisionBuddy;
using Microsoft.Xna.Framework.Content;
using PrimitiveBuddy;
using System;
using System.Linq;

namespace AnimationLibExample
{
    /// <summary>
    /// Two fighters in front of a background picture, lit from the direction of the mouse.
    /// A changes the preset, Space turns the effect on and off, Escape quits.
    /// </summary>
    public class Game1 : Game
    {
        readonly GraphicsDeviceManager graphics;
        readonly CelShade celShade;
        Renderer Renderer;
        readonly DirectionLight light = new DirectionLight(Vector3.UnitZ, Color.White);

        SpriteBatch spriteBatch;
        Texture2D background;

        KeyboardState prevKeyboard;
        int presetIndex = 0;
        bool effectOn = true;


        KeyboardState lastKeyboardState;
        FontBuddy font = new FontBuddy();

        int _currentAnimation;
        Vector2 _position;
        DrawList Drawlist { get; set; }
        GameClock Clock;
        float Scale { get; set; } = 1f;

        public AnimationContainer Animations { get; private set; }

        List<string> AnimationNames { get; set; }

        ResolutionComponent Resolution { get; set; }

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

            _currentAnimation = 0;
            _position = new Vector2(0.0f);
            Drawlist = new DrawList();
            Clock = new GameClock();

            Mappings.UseKeyboard[0] = true;

            AnimationNames = new List<string>();

            Animations = new AnimationContainer(Scale);
        }

        protected override void Initialize()
        {
            //This calls LoadContent, which has to happen before the first Resize.
            lastKeyboardState = Keyboard.GetState();

            Resolution = new ResolutionComponent(this, graphics, new Point(1280, 720), new Point(1280, 720), false, true, false);

            ShowPreset();

            base.Initialize();
        }

        protected override void LoadContent()
        {
            base.LoadContent();

            spriteBatch = new SpriteBatch(GraphicsDevice);
            celShade.LoadContent(spriteBatch, Content, GraphicsDevice);

            background = Content.Load<Texture2D>("Braid_screenshot8");

            font.LoadContent(Content, @"ArialBlack24");

            Renderer = new Renderer(this, Content);
            Renderer.AmbientColor = new Color(.2f, .2f, .2f);
            Renderer.ClearLights();
            Renderer.AddDirectionalLight(new Vector3(0f, 1f, .1f), new Color(.2f, 0f, .3f, 0.5f));
            Renderer.AddDirectionalLight(new Vector3(-.5f, -1f, -.1f), new Color(1f, .7f, 0.25f, 0.8f));
            Renderer.AddDirectionalLight(new Vector3(.5f, -1f, .6f), new Color(1f, 1f, .75f, 0.9f));

            Renderer.Camera.IgnoreWorldBoundary = true;

            _position = Resolution.TitleSafeArea.Center.ToVector2();

            Renderer.LoadContent(GraphicsDevice);

            try
            {
                //LoadMai(Content);
                //LoadMaiJson(Content);
                //LoadGrimoireGoblin(Content);
                //LoadDan(Content);
                LoadMegaMan(Content);
            }
            catch (Exception ex)
            {
                throw new Exception("Darn! Couldn't load the thing.", ex);
            }

            AnimationNames = Animations.Animations.Keys.ToList();

            //start the time
            Clock.Start();
            Animations.SetAnimation(AnimationNames[_currentAnimation], EPlayback.Forwards);

            AddPointToCamera(_position, 256f);
            Renderer.Camera.BeginScene(true);
        }

        protected override void UnloadContent()
        {
            celShade.Dispose();
            Renderer.Dispose();
        }

        protected override void Update(GameTime gameTime)
        {
            if (Keyboard.GetState().IsKeyDown(Keys.Escape))
            {
                Exit();
            }

            base.Update(gameTime);

            Clock.Update(gameTime);

            Renderer.Camera.Update(Clock);
            Renderer.Update(gameTime);

            KeyboardState currentState = Keyboard.GetState();

            if (WasPressed(currentState, Keys.S))
            {
                presetIndex = (presetIndex + 1) % CelShadeSettings.PresetSettings.Length;
                ShowPreset();
            }

            if (WasPressed(currentState, Keys.X))
            {
                effectOn = !effectOn;
                ShowPreset();
            }
            if (WasPressed(currentState, Keys.A))
            {
                //increment the animation
                if (_currentAnimation < (Animations.Animations.Count - 1))
                {
                    _currentAnimation++;
                    Animations.SetAnimation(AnimationNames[_currentAnimation], EPlayback.Forwards);
                }
            }
            else if (WasPressed(currentState, Keys.Z))
            {
                //decrement the animation
                if (_currentAnimation > 0)
                {
                    _currentAnimation--;
                    Animations.SetAnimation(AnimationNames[_currentAnimation], EPlayback.Forwards);
                }
            }

            prevKeyboard = currentState;
            Animations.Update(Clock, _position, false, 0f, false);
            Animations.UpdateRagdoll();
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

        protected override void Draw(GameTime gameTime)
        {
            var screen = GraphicsDevice.Viewport.Bounds;

            //The background isn't cel shaded, so draw it first, the normal way.
            spriteBatch.Begin();
            spriteBatch.Draw(background, screen, Color.White);
            spriteBatch.End();

            //Two overlapping fighters, standing near the bottom of the window.
            DrawFighter(_position, gameTime);
            DrawFighter(_position, gameTime);

            //Draw any debug information
            Renderer.SpriteBatchBeginNoEffect(BlendState.AlphaBlend, Resolution.TransformationMatrix());

            //write the name of the current animation
            var pos = new Vector2(Resolution.TitleSafeArea.Left, Resolution.TitleSafeArea.Top);
            if (null != Animations.CurrentAnimation)
            {
                font.Write(Animations.CurrentAnimation.Name,
                           pos, Justify.Left, 1.0f, Color.White, Renderer.SpriteBatch, Clock);
            }
            pos.Y += 24;

            Renderer.SpriteBatchEnd();

            base.Draw(gameTime);
        }

        /// <summary>
        /// Running all three steps for each fighter gives each one its own outline.
        /// </summary>
        void DrawFighter(Vector2 position, GameTime gameTime)
        {
            AddPointToCamera(position, 256f);

            if (!effectOn)
            {
                DrawLit(position);
                return;
            }

            celShade.BeginDraw();
            DrawLit(position);

            celShade.BeginUnlit();
            DrawUnlit(position);

            celShade.Draw(gameTime);
        }

        void DrawLit(Vector2 position)
        {
            Renderer.Camera.BeginScene(false);

            //set up the drawlist
            Drawlist.Set(0.0f, Color.White, 1f);
            Drawlist.Flush();

            //draw the character
            Animations.Render(Drawlist);
            Renderer.SpriteBatchBegin(BlendState.AlphaBlend, Renderer.Camera.TranslationMatrix * Resolution.TransformationMatrix(), SpriteSortMode.Immediate);

            Drawlist.Render(Renderer);
            Renderer.SpriteBatchEnd();


        }

        /// <summary>
        /// Draw a fighter's plain paint colors: white ambient light and no other lights.
        /// </summary>
        void DrawUnlit(Vector2 position)
        {
            //ClearLights empties the renderer's own lists, so copy them first.
            var ambientColor = Renderer.AmbientColor;
            var directionLights = Renderer.DirectionLights.ToArray();
            var pointLights = Renderer.PointLights.ToArray();

            Renderer.ClearLights();
            Renderer.AmbientColor = Color.White;

            DrawLit(position);

            Renderer.AmbientColor = ambientColor;
            Renderer.DirectionLights.AddRange(directionLights);
            Renderer.PointLights.AddRange(pointLights);
        }

        public void LoadMegaMan(ContentManager content)
        {
            var modelFile = new Filename();
            var animationFile = new Filename();

            modelFile.SetRelFilename(@"MegaMan\MegaManModel.xml");
            animationFile.SetRelFilename(@"MegaMan\MegaManAnimations.xml");

            Animations.ReadSkeletonXml(modelFile, Renderer, content);
            Animations.ReadAnimationXml(animationFile, content);
        }

        private void AddPointToCamera(Vector2 position, float radius)
        {
            //Add the upperleft and lowercorners.  That will fit the whole circle in camera
            Renderer.Camera.AddPoint(position);
            Renderer.Camera.AddPoint(new Vector2((position.X - radius), (position.Y - radius)));
            Renderer.Camera.AddPoint(new Vector2((position.X + radius), (position.Y + radius)));
        }
    }
}
