using Microsoft.Xna.Framework;
using System;

namespace CelShadeBuddy
{
    /// <summary>
    /// Class holds all the settings used to tweak the cel shade effect.
    /// </summary>
    public class CelShadeSettings
    {
        #region Fields

        int bands;
        float ambientLevel;
        float shadowBrightness;
        float outlineWidth;

        #endregion

        #region Properties

        /// <summary>
        /// Name of a preset cel shade setting, for display to the user.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// How many steps of light there are, from darkest to brightest.
        /// At least 2.
        /// </summary>
        public int Bands
        {
            get { return bands; }
            set { bands = Math.Max(value, 2); }
        }

        /// <summary>
        /// Any light at or below this level falls in the darkest band.
        /// Set it to match the ambient light in your game.
        /// From 0 to 0.99.
        /// </summary>
        public float AmbientLevel
        {
            get { return ambientLevel; }
            //The shader divides by 1 - AmbientLevel, so this can never reach 1.
            set { ambientLevel = MathHelper.Clamp(value, 0f, 0.99f); }
        }

        /// <summary>
        /// How bright the darkest band is drawn, from 0 (black) to 1 (full brightness).
        /// </summary>
        public float ShadowBrightness
        {
            get { return shadowBrightness; }
            set { shadowBrightness = MathHelper.Clamp(value, 0f, 1f); }
        }

        /// <summary>
        /// How wide the outline is, in pixels. 0 turns outlines off.
        /// </summary>
        public float OutlineWidth
        {
            get { return outlineWidth; }
            set { outlineWidth = Math.Max(value, 0f); }
        }

        /// <summary>
        /// The ink color used to draw the outline.
        /// </summary>
        public Color OutlineColor { get; set; }

        #endregion

        #region Methods

        /// <summary>
        /// Constructs a new cel shade settings descriptor.
        /// Values outside their allowed range are clamped.
        /// </summary>
        /// <param name="outlineColor">The ink color, or null for black.</param>
        public CelShadeSettings(string name,
            int bands = 3,
            float ambientLevel = 0.35f,
            float shadowBrightness = 0.35f,
            float outlineWidth = 3f,
            Color? outlineColor = null)
        {
            Name = name;
            Bands = bands;
            AmbientLevel = ambientLevel;
            ShadowBrightness = shadowBrightness;
            OutlineWidth = outlineWidth;
            OutlineColor = outlineColor ?? Color.Black;
        }

        /// <summary>
        /// Table of preset cel shade settings, used by the sample program.
        /// </summary>
        public static CelShadeSettings[] PresetSettings =
        {
            //                   Name            Bands Ambient Shadow Width
            new CelShadeSettings("Default",      3,    0.35f,  0.35f, 3f),
            new CelShadeSettings("Two-Tone",     2,    0.35f,  0.5f,  3f),
            new CelShadeSettings("Soft",         4,    0.35f,  0.6f,  2f),
            new CelShadeSettings("Heavy Ink",    2,    0.35f,  0.2f,  6f),
            new CelShadeSettings("Outline Only", 2,    0.35f,  1f,    3f),
            new CelShadeSettings("Super Soft",   8,   0.2f,  0.7f, 2f),
        };

        #endregion Methods
    }
}
