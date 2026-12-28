# CelShadeBuddy
Add cel shading to 2D characters in MonoGame projects.

CelShadeBuddy gives normal-mapped 2D characters flat bands of light and an ink outline, like a cartoon or a comic. It only touches the characters. Your background stays exactly as you drew it.

It works with any normal map shader. The examples below use [RenderBuddy](https://github.com/dmanning23/RenderBuddy). For a complete game, see [CelShadeBuddyExample](CelShadeBuddyExample/Game1.cs).

## How it works
You draw your characters twice each frame: once with their lights (lit), and once showing only their paint colors (unlit). CelShadeBuddy uses the two pictures to do two things.

**Bands.** Normal lighting fades smoothly from bright to dark. Cel shading has a few flat steps instead. A dark pixel in the lit picture might be in shadow, or it might just be dark paint. Dividing the lit color by the unlit color cancels out the paint and leaves only the light. For example, if red paint is 0.8 and the lit pixel is 0.4, that pixel got 0.4 / 0.8 = 50% light.

That number is rounded down to one of the steps, and the paint is redrawn at that step's brightness. Only the range above `AmbientLevel` is split into steps, because ambient light keeps everything at least that bright. With the default settings, 35% to 100% is split into 3 equal steps, so the second step starts at about 57% light and the third at about 78%. The 50% pixel is therefore in the darkest band.

Because the steps depend only on the light, white and navy clothes get their bands in the same places.

**Outline.** Everything outside the character is transparent. For each pixel, the shader looks in eight directions, up to `OutlineWidth` pixels away. If it finds part of a character there, it puts ink behind that pixel. The result is the character's silhouette, grown by a few pixels and filled with ink.

## Setup
1. Add the NuGet package to your project: https://www.nuget.org/packages/CelShadeBuddy/

2. Copy [CelShade.fx](Content/CelShade.fx) into your game's `Content` folder and add it to `Content.mgcb`, using the MGCB Editor. It must be loadable as `"CelShade"`, so keep it at the top level.

3. Create the `CelShade` object in your Game's **constructor**. It changes how the graphics device is set up, so it has to exist before the device does. Use the HiDef graphics profile:
```csharp
using CelShadeBuddy;

public Game1()
{
    graphics = new GraphicsDeviceManager(this)
    {
        GraphicsProfile = GraphicsProfile.HiDef
    };
    celShade = new CelShade(graphics);
}
```

4. Load it in `LoadContent`:
```csharp
celShade.LoadContent(spriteBatch, Content, GraphicsDevice);
```

5. Call `celShade.Resize()` whenever the back buffer changes size, and `celShade.Dispose()` when you're done with it.

## Drawing a frame
Draw the background first, then the characters:
```csharp
DrawBackground();

celShade.BeginDraw();
DrawFighter();           // with its lights

celShade.BeginUnlit();
DrawFighterUnlit();      // the same fighter in the same place, without its lights

celShade.Draw(gameTime); // adds the bands and outline, and draws over the background
```
Calling these out of order throws an `InvalidOperationException`.

### The unlit pass with RenderBuddy
"Unlit" means white ambient light and no other lights. Swap the lights out, draw, and put them back:
```csharp
void DrawFighter()
{
    renderer.SpriteBatchBegin(BlendState.AlphaBlend, Matrix.Identity);
    renderer.Draw(fighter, position, Color.White, Color.White, 0f, false, 1f, 0f);
    renderer.SpriteBatchEnd();
}

void DrawFighterUnlit()
{
    // ClearLights empties the renderer's own lists, so copy them first.
    var ambientColor = renderer.AmbientColor;
    var directionLights = renderer.DirectionLights.ToArray();
    var pointLights = renderer.PointLights.ToArray();

    renderer.ClearLights();
    renderer.AmbientColor = Color.White;

    DrawFighter();

    renderer.AmbientColor = ambientColor;
    renderer.DirectionLights.AddRange(directionLights);
    renderer.PointLights.AddRange(pointLights);
}
```

### Things to know
- **Draw characters with `BlendState.AlphaBlend`**, using premultiplied textures. The content pipeline makes those by default.
- **Outlines go around everything drawn in one round.** For separate outlines, run all three calls once per fighter. For one shared outline, draw everyone in a single round.
- **Match `AmbientLevel` to your game's ambient light.** If it's too low, the darkest band never appears. If it's too high, too much of the character falls into it. RenderBuddy's default ambient light is 0.35, and so is the default `AmbientLevel`.
- **Sprites without a normal map get the outline but no bands.** RenderBuddy doesn't light them, so they keep their full brightness.
- **Point your light toward the viewer.** RenderBuddy's default light direction is (0, -1, 0.2), which is almost straight down from above. Surfaces facing the viewer get only about 0.55 light. That is just under the first step (about 0.57 with the default settings), so characters look mostly in shadow. Use a light direction with a larger z, such as (0, -1, 1).
- **If you use RenderBuddy's point lights, use version 5.1.0 or later**, and copy its new `AnimationBuddyShader.fx` into your game. Older versions put point lights in the wrong place in two cases: upside down on sprites drawn straight to the window on OpenGL, and off by the size of the black bars in letterboxed games. If your game flips or shifts its lights to make up for that, remove that when you update.
- **If your game draws into its own render target**, create that target with `RenderTargetUsage.PreserveContents`. Otherwise the background is erased when CelShadeBuddy switches targets. It must also be the same size as the back buffer.

## Settings
```csharp
celShade.Settings = new CelShadeSettings("My Style", bands: 3, outlineWidth: 4f);
```

| Setting | Meaning | Default |
|---|---|---|
| `Name` | A name to show the player | |
| `Bands` | How many steps of light there are. At least 2 | 3 |
| `AmbientLevel` | Light at or below this is in the darkest band. 0 to 0.99 | 0.35 |
| `ShadowBrightness` | How bright the darkest band is, from 0 (black) to 1 (full brightness) | 0.35 |
| `OutlineWidth` | Outline width in pixels. 0 turns it off. Looks best up to about 8 | 3 |
| `OutlineColor` | The ink color | Black |

## Presets
```csharp
celShade.Settings = CelShadeSettings.PresetSettings[0]; // pick a number 0-4
```

| # | Name | `Bands` | `AmbientLevel` | `ShadowBrightness` | `OutlineWidth` |
|---|---|---|---|---|---|
| 0 | Default | 3 | 0.35 | 0.35 | 3 |
| 1 | Two-Tone | 2 | 0.35 | 0.5 | 3 |
| 2 | Soft | 4 | 0.35 | 0.6 | 2 |
| 3 | Heavy Ink | 2 | 0.35 | 0.2 | 6 |
| 4 | Outline Only | 2 | 0.35 | 1 | 3 |

## Running the example
```
dotnet run --project CelShadeBuddyExample
```
Move the mouse to move the light. A changes the preset, Space turns the effect on and off, and Escape quits.
