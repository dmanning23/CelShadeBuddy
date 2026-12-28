using Microsoft.Xna.Framework;
using System.Linq;

namespace CelShadeBuddy.Tests
{
    public static class SettingsTests
    {
        public static void Run()
        {
            var s = new CelShadeSettings("x", bands: 1, ambientLevel: 1f, shadowBrightness: 2f, outlineWidth: -1f);
            Check.That("bands min 2", s.Bands == 2);
            Check.That("ambient max 0.99", s.AmbientLevel == 0.99f);
            Check.That("shadow max 1", s.ShadowBrightness == 1f);
            Check.That("width min 0", s.OutlineWidth == 0f);
            s.Bands = 0;
            Check.That("setter clamps too", s.Bands == 2);
            Check.That("ink defaults to black", s.OutlineColor == Color.Black);
            Check.That("preset names", CelShadeSettings.PresetSettings.Select(p => p.Name)
                .SequenceEqual(new[] { "Default", "Two-Tone", "Soft", "Heavy Ink", "Outline Only" }));
        }
    }
}
