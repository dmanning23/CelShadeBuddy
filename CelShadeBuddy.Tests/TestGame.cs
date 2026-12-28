using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CelShadeBuddy.Tests
{
    /// <summary>
    /// Opens a small window so the effect can run on a real graphics device,
    /// runs the effect tests on the first Draw, then exits.
    /// </summary>
    public class TestGame : Game
    {
        readonly GraphicsDeviceManager graphics;
        readonly CelShade celShade;
        bool started;

        /// <summary>
        /// True once every effect test has run without an exception escaping.
        /// </summary>
        public bool Finished { get; private set; }

        public TestGame()
        {
            graphics = new GraphicsDeviceManager(this)
            {
                GraphicsProfile = GraphicsProfile.HiDef,
                PreferredBackBufferWidth = 320,
                PreferredBackBufferHeight = 240
            };
            celShade = new CelShade(graphics);
            Content.RootDirectory = "Content";
        }

        protected override void Draw(GameTime gameTime)
        {
            if (started)
            {
                return;
            }
            started = true;

            using (var tests = new EffectTests(graphics, celShade, Content))
            {
                tests.Run();
            }

            Finished = true;
            Exit();
        }
    }
}
