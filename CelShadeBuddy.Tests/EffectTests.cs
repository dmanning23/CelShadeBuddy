using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Linq;

namespace CelShadeBuddy.Tests
{
    /// <summary>
    /// Draws rectangles through the effect and checks the pixels that come out.
    /// "Light" is simulated by drawing the lit copy darker than the unlit one.
    /// </summary>
    public sealed class EffectTests : IDisposable
    {
        const int Tolerance = 2;

        static readonly Color Background = Color.CornflowerBlue;
        static readonly Rectangle Box = new Rectangle(100, 100, 20, 20);

        readonly GraphicsDeviceManager graphics;
        readonly GraphicsDevice device;
        readonly ContentManager content;
        readonly CelShade celShade;
        readonly SpriteBatch spriteBatch;
        readonly Texture2D white;
        readonly RenderTarget2D output;

        public EffectTests(GraphicsDeviceManager graphics, CelShade celShade, ContentManager content)
        {
            this.graphics = graphics;
            this.celShade = celShade;
            this.content = content;
            device = graphics.GraphicsDevice;

            spriteBatch = new SpriteBatch(device);
            white = new Texture2D(device, 1, 1);
            white.SetData(new[] { Color.White });

            var pp = device.PresentationParameters;
            output = new RenderTarget2D(device, pp.BackBufferWidth, pp.BackBufferHeight, false,
                SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);

            celShade.LoadContent(spriteBatch, content, device);
        }

        public void Dispose()
        {
            device.SetRenderTarget(null);
            celShade.Dispose();
            output.Dispose();
            white.Dispose();
            spriteBatch.Dispose();
        }

        public void Run()
        {
            Banding();
            Outlines();
            Targets();
            DeviceState();
            WrongOrder();
            Lifecycle();
        }

        #region Tests

        void Banding()
        {
            var settings = NoOutline();
            var paint = Color.White;

            CheckColor("darkest band, light 0.35", Shade(settings, paint, 0.35f), Lit(paint, 0.35f));
            CheckColor("darkest band, light 0.5", Shade(settings, paint, 0.5f), Lit(paint, 0.35f));
            CheckColor("middle band", Shade(settings, paint, 0.65f), Lit(paint, 0.675f));
            CheckColor("top band", Shade(settings, paint, 0.9f), paint);

            foreach (var costume in new[] { new Color(200, 40, 40), new Color(30, 30, 90) })
            {
                CheckColor($"paint doesn't move bands, {Rgb(costume)}",
                    Shade(settings, costume, 0.65f), Lit(costume, 0.675f));
            }

            paint = new Color(230, 128, 77);
            foreach (var extra in new[] { 0.1f, 0.35f })
            {
                var pixels = Render(settings,
                    () => { Fill(Box, paint); Fill(Box, Lit(paint, extra), BlendState.Additive); },
                    () => Fill(Box, paint));
                CheckColor($"too much light, {1f + extra}", Center(pixels), paint);
            }

            CheckColor("colored light kept",
                Shade(settings, new Color(1f, 0.5f, 0.5f), Color.White), new Color(1f, 0.506f, 0.506f));
            CheckColor("black paint", Shade(settings, Color.Black, Color.Black), Color.Black);
            CheckColor("no normal map", Shade(settings, paint, paint), paint);

            settings.AmbientLevel = 0f;
            CheckColor("no ambient", Shade(settings, Color.Black, Color.White), Lit(Color.White, 0.35f));
        }

        void Outlines()
        {
            var paint = new Color(30, 30, 90);
            var settings = NoOutline();
            settings.OutlineWidth = 3f;
            settings.OutlineColor = Color.Red;

            var pixels = Render(settings, () => Fill(Box, paint), () => Fill(Box, paint));
            CheckOutline("outline", pixels, paint, settings.OutlineColor);

            // Additive drawing pushes the captured alpha to 2. The ink is a middling
            // color so that doubling it would show up in the result.
            settings.OutlineColor = new Color(128, 40, 0);
            pixels = Render(settings,
                () => { Fill(Box, paint); Fill(Box, Lit(paint, 0.35f), BlendState.Additive); },
                () => Fill(Box, paint));
            CheckOutline("outline with alpha above 1", pixels, paint, settings.OutlineColor);

            var half = new Color(128, 128, 128, 128);
            pixels = Render(NoOutline(), () => Fill(Box, half), () => Fill(Box, half), Color.White);
            CheckColor("no fringe", Center(pixels), Color.White);

            // Faded white over white is still white, unless ink shows through the character.
            pixels = Render(new CelShadeSettings("Default"),
                () => Fill(Box, half), () => Fill(Box, half), Color.White);
            CheckColor("faded character isn't inked over", Center(pixels), Color.White);

            // The outline fades with the character: half ink, half background.
            pixels = Render(new CelShadeSettings("Default"), () => Fill(Box, half), () => Fill(Box, half));
            CheckSides("faded outline, 2 px outside", pixels, 2, Lit(Background, 1f - half.A / 255f));

            // Two fighters, one full round each. The second one's ink goes over the first.
            settings.OutlineColor = Color.Red;
            var second = new Rectangle(Box.X + 10, Box.Y, Box.Width, Box.Height);
            var secondPaint = new Color(200, 200, 40);
            ClearOutput(Background);
            Round(settings, () => Fill(Box, paint), () => Fill(Box, paint));
            Round(settings, () => Fill(second, secondPaint), () => Fill(second, secondPaint));
            pixels = ReadOutput();
            var y = Box.Center.Y;
            CheckColor("separate outlines, first box", At(pixels, Box.X + 2, y), paint);
            CheckColor("separate outlines, ink between", At(pixels, second.X - 2, y), Color.Red);
            CheckColor("separate outlines, second box", At(pixels, second.X + 2, y), secondPaint);
        }

        void Targets()
        {
            var paint = new Color(30, 30, 90);
            var settings = NoOutline();

            // Straight to the back buffer.
            device.SetRenderTarget(null);
            device.Clear(Background);
            Round(settings, () => Fill(Box, paint), () => Fill(Box, paint));
            var pixels = new Color[output.Width * output.Height];
            device.GetBackBufferData(pixels);
            var changed = Enumerable.Range(0, pixels.Length)
                .Where(i => !Box.Contains(i % output.Width, i / output.Width))
                .Count(i => !Near(pixels[i], Background));
            Check.That("background safe", changed == 0, $"{changed} background pixels changed");
            CheckColor("background safe, box drawn", Center(pixels), paint);

            // A letterboxed viewport: (0,0) for the game is (20,10) on the target.
            var viewport = new Viewport(20, 10, 100, 80);
            var corner = new Rectangle(0, 0, 20, 20);
            ClearOutput(Background);
            device.Viewport = viewport;
            Round(settings, () => Fill(corner, paint), () => Fill(corner, paint));
            var after = device.Viewport;
            pixels = ReadOutput();
            CheckColor("letterbox, first pixel", At(pixels, 20, 10), paint);
            CheckColor("letterbox, last pixel", At(pixels, 39, 29), paint);
            CheckColor("letterbox, before box", At(pixels, 19, 9), Background);
            CheckColor("letterbox, after box", At(pixels, 40, 30), Background);
            Check.That("letterbox, viewport restored", after.Bounds == viewport.Bounds, after.Bounds.ToString());

            // The box touches the viewport's edge. That edge isn't part of its silhouette,
            // so no ink may spill into the letterbox bars.
            var outlined = NoOutline();
            outlined.OutlineWidth = 3f;
            outlined.OutlineColor = Color.Red;
            ClearOutput(Background);
            device.Viewport = viewport;
            Round(outlined, () => Fill(corner, paint), () => Fill(corner, paint));
            pixels = ReadOutput();
            CheckColor("letterbox outline, bar left of box", At(pixels, 19, 20), Background);
            CheckColor("letterbox outline, bar above box", At(pixels, 30, 9), Background);
            CheckColor("letterbox outline, ink right of box", At(pixels, 41, 20), Color.Red);

            ClearOutput(Background);
            Round(settings, () => Fill(Box, paint), () => Fill(Box, paint));
            var bound = device.GetRenderTargets();
            Check.That("nested target restored", bound.Length == 1 && bound[0].RenderTarget == output);
        }

        void DeviceState()
        {
            var paint = new Color(30, 30, 90);
            var scissor = new Rectangle(5, 5, 50, 50);

            // Set these after ClearOutput, because switching targets resets the scissor rectangle.
            ClearOutput(Background);
            device.SamplerStates[1] = SamplerState.PointWrap;
            device.ScissorRectangle = scissor;
            Round(NoOutline(), () => Fill(Box, paint), () => Fill(Box, paint));

            var sampler = device.SamplerStates[1];
            Check.That("sampler 1 restored", sampler == SamplerState.PointWrap, $"{sampler}");
            var after = device.ScissorRectangle;
            Check.That("scissor rectangle restored", after == scissor, after.ToString());
        }

        void WrongOrder()
        {
            CheckThrows("BeginUnlit first", c => c.BeginUnlit());
            CheckThrows("Draw right after BeginDraw", c => c.Draw(new GameTime()), c => c.BeginDraw());
            CheckThrows("BeginDraw twice", c => c.BeginDraw(), c => c.BeginDraw());
        }

        void Lifecycle()
        {
            var paint = new Color(30, 30, 90);

            CheckNoThrow("Resize then a full round", () =>
            {
                celShade.Resize();
                CheckColor("round after Resize", Shade(NoOutline(), paint, paint), paint);
            });

            CheckNoThrow("Resize while minimized to zero size", () =>
            {
                var pp = device.PresentationParameters;
                int width = pp.BackBufferWidth, height = pp.BackBufferHeight;
                try
                {
                    pp.BackBufferWidth = 0;
                    pp.BackBufferHeight = 0;
                    celShade.Resize();
                }
                finally
                {
                    pp.BackBufferWidth = width;
                    pp.BackBufferHeight = height;
                    celShade.Resize();
                }
            });

            CheckNoThrow("Dispose twice", () =>
            {
                var c = NewCelShade();
                c.Dispose();
                c.Dispose();
            });

            CheckNoThrow("Resize before LoadContent", () => new CelShade(graphics).Resize());

            CheckNoThrow("Dispose before LoadContent", () => new CelShade(graphics).Dispose());
        }

        #endregion

        #region Helpers

        static CelShadeSettings NoOutline()
        {
            return new CelShadeSettings("test", outlineWidth: 0f);
        }

        CelShade NewCelShade()
        {
            var c = new CelShade(graphics);
            c.LoadContent(spriteBatch, content, device);
            return c;
        }

        /// <summary>An opaque color with its brightness multiplied by the light.</summary>
        static Color Lit(Color paint, float light)
        {
            return new Color(paint.ToVector3() * light);
        }

        void Fill(Rectangle rect, Color color, BlendState blend = null)
        {
            spriteBatch.Begin(SpriteSortMode.Deferred, blend ?? BlendState.AlphaBlend);
            spriteBatch.Draw(white, rect, color);
            spriteBatch.End();
        }

        void ClearOutput(Color background)
        {
            device.SetRenderTarget(output);
            device.Clear(background);
        }

        Color[] ReadOutput()
        {
            device.SetRenderTarget(null);
            var pixels = new Color[output.Width * output.Height];
            output.GetData(pixels);
            return pixels;
        }

        /// <summary>One BeginDraw / BeginUnlit / Draw, onto whatever target is bound.</summary>
        void Round(CelShadeSettings settings, Action drawLit, Action drawUnlit)
        {
            celShade.Settings = settings;
            celShade.BeginDraw();
            drawLit();
            celShade.BeginUnlit();
            drawUnlit();
            celShade.Draw(new GameTime());
        }

        Color[] Render(CelShadeSettings settings, Action drawLit, Action drawUnlit, Color? background = null)
        {
            ClearOutput(background ?? Background);
            Round(settings, drawLit, drawUnlit);
            return ReadOutput();
        }

        /// <summary>Draws the box with these two colors and returns its center pixel.</summary>
        Color Shade(CelShadeSettings settings, Color lit, Color unlit)
        {
            return Center(Render(settings, () => Fill(Box, lit), () => Fill(Box, unlit)));
        }

        Color Shade(CelShadeSettings settings, Color paint, float light)
        {
            return Shade(settings, Lit(paint, light), paint);
        }

        Color At(Color[] pixels, int x, int y)
        {
            return pixels[y * output.Width + x];
        }

        Color Center(Color[] pixels)
        {
            return At(pixels, Box.Center.X, Box.Center.Y);
        }

        void CheckOutline(string name, Color[] pixels, Color paint, Color ink)
        {
            CheckColor($"{name}, center", Center(pixels), paint);

            CheckSides($"{name}, 2 px outside", pixels, 2, ink);
            CheckSides($"{name}, 5 px outside", pixels, 5, Background);
        }

        /// <summary>Checks the pixel n outside the middle of each side of the box.</summary>
        void CheckSides(string name, Color[] pixels, int n, Color expected)
        {
            // The last pixel inside the box is Right - 1, so "n pixels outside" on
            // the right and bottom starts counting from there.
            var c = Box.Center;
            CheckColor($"{name} left", At(pixels, Box.Left - n, c.Y), expected);
            CheckColor($"{name} right", At(pixels, Box.Right - 1 + n, c.Y), expected);
            CheckColor($"{name} top", At(pixels, c.X, Box.Top - n), expected);
            CheckColor($"{name} bottom", At(pixels, c.X, Box.Bottom - 1 + n), expected);
        }

        static bool Near(Color a, Color b)
        {
            return Math.Abs(a.R - b.R) <= Tolerance
                && Math.Abs(a.G - b.G) <= Tolerance
                && Math.Abs(a.B - b.B) <= Tolerance
                && Math.Abs(a.A - b.A) <= Tolerance;
        }

        static string Rgb(Color c)
        {
            return $"({c.R},{c.G},{c.B})";
        }

        static void CheckColor(string name, Color actual, Color expected)
        {
            var ok = Near(actual, expected);
            Check.That(name, ok, ok ? "" : $"expected {expected}, got {actual}");
        }

        /// <summary>
        /// Runs the setup calls, then checks that the last call throws. Uses a new
        /// CelShade, because a wrong call leaves it in the middle of a round.
        /// </summary>
        void CheckThrows(string name, Action<CelShade> act, params Action<CelShade>[] setup)
        {
            var c = NewCelShade();
            try
            {
                foreach (var step in setup)
                {
                    step(c);
                }

                try
                {
                    act(c);
                    Check.That($"wrong order, {name}", false, "nothing was thrown");
                }
                catch (InvalidOperationException)
                {
                    Check.That($"wrong order, {name}", true);
                }
            }
            finally
            {
                device.SetRenderTarget(null);
                c.Dispose();
            }
        }

        static void CheckNoThrow(string name, Action act)
        {
            try
            {
                act();
                Check.That(name, true);
            }
            catch (Exception ex)
            {
                Check.That(name, false, ex.Message);
            }
        }

        #endregion
    }
}
