using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RenderBuddy;
using System;

namespace CelShadeBuddyExample
{
    /// <summary>
    /// Makes a simple fighter out of ellipses, so the example doesn't need any character art.
    /// </summary>
    public static class FighterArt
    {
        public const int Width = 200;
        public const int Height = 320;

        static readonly Color Skin = new Color(236, 180, 140);

        /// <summary>
        /// Creates the picture of a fighter and the normal map that goes with it.
        /// </summary>
        public static TextureInfo Create(GraphicsDevice device, Color top, Color pants)
        {
            var colors = new Vector4[Width * Height];
            var normals = new Vector3[Width * Height];

            //Back to front: later shapes cover earlier ones.
            AddEllipse(colors, normals, new Vector2(76, 244), new Vector2(25, 72), pants);
            AddEllipse(colors, normals, new Vector2(124, 244), new Vector2(25, 72), pants);
            AddEllipse(colors, normals, new Vector2(100, 134), new Vector2(48, 68), top);
            AddEllipse(colors, normals, new Vector2(46, 136), new Vector2(18, 62), Skin);
            AddEllipse(colors, normals, new Vector2(154, 136), new Vector2(18, 62), Skin);
            AddEllipse(colors, normals, new Vector2(100, 42), new Vector2(32, 36), Skin);

            var colorData = new Color[colors.Length];
            var normalData = new Color[normals.Length];
            for (int i = 0; i < colors.Length; i++)
            {
                colorData[i] = new Color(colors[i]);

                //A normal goes from -1 to 1, but a texture can only hold 0 to 1.
                normalData[i] = new Color((normals[i] + Vector3.One) / 2f);
            }

            var texture = new Texture2D(device, Width, Height);
            texture.SetData(colorData);

            var normalMap = new Texture2D(device, Width, Height);
            normalMap.SetData(normalData);

            return new TextureInfo(texture, normalMap);
        }

        /// <summary>
        /// Paints an ellipse, with normals that make the light treat it like a ball.
        /// </summary>
        static void AddEllipse(Vector4[] colors, Vector3[] normals, Vector2 center, Vector2 radius, Color color)
        {
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    //Where this pixel is on the ball: 0 is the center, a length of 1 is the edge.
                    //Texture y points down and so do RenderBuddy's normals, so no flip is needed.
                    var offset = (new Vector2(x + 0.5f, y + 0.5f) - center) / radius;
                    float distance = offset.Length();

                    //Fade out over about one pixel, so the edge isn't jagged.
                    float alpha = MathHelper.Clamp((1f - distance) * Math.Min(radius.X, radius.Y) + 0.5f, 0f, 1f);
                    if (alpha <= 0f)
                    {
                        continue;
                    }

                    //The middle of a ball faces the viewer (z) and the edge faces sideways.
                    var normal = Vector3.Normalize(new Vector3(
                        offset, (float)Math.Sqrt(Math.Max(1f - distance * distance, 0f))));

                    int i = y * Width + x;

                    //Multiplying the whole color by alpha makes it premultiplied.
                    colors[i] = color.ToVector4() * alpha + colors[i] * (1f - alpha);

                    if (alpha >= 0.5f || normals[i] == Vector3.Zero)
                    {
                        normals[i] = normal;
                    }
                }
            }
        }
    }
}
