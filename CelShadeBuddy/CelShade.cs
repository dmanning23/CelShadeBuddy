using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using System;

namespace CelShadeBuddy
{
    /// <summary>
    /// Draws characters with flat bands of light and an ink outline, on top of
    /// whatever has already been drawn.
    /// Each frame: call BeginDraw and draw the characters with their lights, call
    /// BeginUnlit and draw them again with white ambient light only, then call Draw.
    /// Draw the characters with BlendState.AlphaBlend.
    /// </summary>
    public class CelShade : IDisposable
    {
        #region Fields

        enum Stage
        {
            Idle,
            Lit,
            Unlit
        }

        SpriteBatch SpriteBatch { get; set; }
        GraphicsDevice GraphicsDevice { get; set; }

        Effect celShadeEffect;

        RenderTargetBinding[] prevRenderTargets;
        Viewport prevViewport;
        Rectangle prevScissorRectangle;
        Stage stage = Stage.Idle;

        RenderTarget2D litRenderTarget;
        RenderTarget2D unlitRenderTarget;

        // Choose what display settings the cel shading should use.
        public CelShadeSettings Settings
        {
            get { return settings; }
            set { settings = value; }
        }

        CelShadeSettings settings = CelShadeSettings.PresetSettings[0];

        #endregion

        /// <summary>
        /// Create this in the constructor of your Game, before the graphics device exists.
        /// </summary>
        public CelShade(GraphicsDeviceManager device)
        {
            //Switching render targets normally erases the back buffer, which would lose the background.
            device.PreparingDeviceSettings += (sender, e) =>
            {
                e.GraphicsDeviceInformation.PresentationParameters.RenderTargetUsage =
                    RenderTargetUsage.PreserveContents;
            };
        }

        #region Initialization

        /// <summary>
        /// Load your graphics content.
        /// </summary>
        public void LoadContent(SpriteBatch spriteBatch, ContentManager content, GraphicsDevice graphicsDevice)
        {
            GraphicsDevice = graphicsDevice;
            SpriteBatch = spriteBatch;

            celShadeEffect = content.Load<Effect>("CelShade");

            Resize();
        }

        /// <summary>
        /// Call this after the size of the back buffer changes.
        /// </summary>
        public void Resize()
        {
            //Nothing is loaded yet. LoadContent will call this again.
            if (GraphicsDevice == null)
            {
                return;
            }

            litRenderTarget?.Dispose();
            unlitRenderTarget?.Dispose();
            litRenderTarget = CreateRenderTarget();
            unlitRenderTarget = CreateRenderTarget();
        }

        RenderTarget2D CreateRenderTarget()
        {
            PresentationParameters pp = GraphicsDevice.PresentationParameters;

            //A minimized window can have a size of zero, which isn't a valid render target.
            int width = Math.Max(pp.BackBufferWidth, 1);
            int height = Math.Max(pp.BackBufferHeight, 1);

            //Lights can add up to more than 1. HdrBlendable keeps those values, an 8-bit format would clip them.
            return new RenderTarget2D(GraphicsDevice, width, height, false,
                                      SurfaceFormat.HdrBlendable, pp.DepthStencilFormat, pp.MultiSampleCount,
                                      RenderTargetUsage.PreserveContents);
        }

        /// <summary>
        /// Unload your graphics content.
        /// </summary>
        public void Dispose()
        {
            litRenderTarget?.Dispose();
            unlitRenderTarget?.Dispose();

            litRenderTarget = null;
            unlitRenderTarget = null;
        }

        #endregion

        #region Draw

        /// <summary>
        /// Call this after drawing the background, then draw the characters with their lights.
        /// </summary>
        public void BeginDraw()
        {
            ChangeStage(Stage.Idle, Stage.Lit, "BeginDraw was called twice. Finish with BeginUnlit and Draw first.");

            prevRenderTargets = GraphicsDevice.GetRenderTargets();
            prevViewport = GraphicsDevice.Viewport;
            prevScissorRectangle = GraphicsDevice.ScissorRectangle;

            BeginCapture(litRenderTarget);
        }

        /// <summary>
        /// Call this after BeginDraw, then draw the same characters again
        /// with white ambient light and no other lights.
        /// </summary>
        public void BeginUnlit()
        {
            ChangeStage(Stage.Lit, Stage.Unlit, "BeginUnlit must be called after BeginDraw.");

            BeginCapture(unlitRenderTarget);
        }

        /// <summary>
        /// Bands the light, adds the outline, and draws the result over the
        /// render target that was active when BeginDraw was called.
        /// </summary>
        public void Draw(GameTime gameTime)
        {
            ChangeStage(Stage.Unlit, Stage.Idle, "Draw must be called after BeginDraw and BeginUnlit.");

            //This also sets the viewport to the whole target, which lines up with the captures.
            GraphicsDevice.SetRenderTargets(prevRenderTargets);

            SetEffectParameters();

            //The effect changes the sampler that reads the unlit target.
            SamplerState prevSamplerState = GraphicsDevice.SamplerStates[1];

            //Only draw the area inside the game's viewport. A character cut off by its edge would
            //otherwise get an outline along the cut, out in the letterbox bars.
            SpriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, null, null, celShadeEffect);
            SpriteBatch.Draw(litRenderTarget, new Vector2(prevViewport.X, prevViewport.Y), prevViewport.Bounds, Color.White);
            SpriteBatch.End();

            //The unlit target can't stay bound as a texture, because the next round draws into it.
            GraphicsDevice.Textures[1] = null;
            GraphicsDevice.SamplerStates[1] = prevSamplerState;
            GraphicsDevice.Viewport = prevViewport;
            GraphicsDevice.ScissorRectangle = prevScissorRectangle;
        }

        void ChangeStage(Stage expected, Stage next, string error)
        {
            if (stage != expected)
            {
                throw new InvalidOperationException(error);
            }
            stage = next;
        }

        /// <summary>
        /// Send all drawing to an empty target, in the same viewport the game was using.
        /// </summary>
        void BeginCapture(RenderTarget2D renderTarget)
        {
            GraphicsDevice.SetRenderTarget(renderTarget);
            GraphicsDevice.Clear(Color.Transparent);
            GraphicsDevice.Viewport = prevViewport;
        }

        void SetEffectParameters()
        {
            //With no width, ink would still show through soft edges and darken them, so use clear ink.
            Vector4 ink = Vector4.Zero;
            if (Settings.OutlineWidth > 0f)
            {
                ink = Color.FromNonPremultiplied(Settings.OutlineColor.ToVector4()).ToVector4();
            }

            EffectParameterCollection parameters = celShadeEffect.Parameters;
            parameters["UnlitTexture"].SetValue(unlitRenderTarget);
            parameters["TexelSize"].SetValue(new Vector2(1f / litRenderTarget.Width, 1f / litRenderTarget.Height));
            parameters["Bands"].SetValue((float)Settings.Bands);
            parameters["AmbientLevel"].SetValue(Settings.AmbientLevel);
            parameters["ShadowBrightness"].SetValue(Settings.ShadowBrightness);
            parameters["OutlineWidth"].SetValue(Settings.OutlineWidth);
            parameters["OutlineColor"].SetValue(ink);
        }

        #endregion
    }
}
