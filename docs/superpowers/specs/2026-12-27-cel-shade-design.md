# CelShadeBuddy design

## Why
Fighting games with 2D, normal-mapped characters should get a cel-shaded look:
flat steps of light and an ink outline. Backgrounds are painted to match, so
the effect only touches characters. Using it should feel like BloomComponent.

## Goals
- Band the light on characters, not their paint colors.
- Outline each character's silhouette.
- Composite the result over a background that is already drawn.

## Not included
- No changes to RenderBuddy or its normal map shader.
- No background processing, 3D support, or lines inside the silhouette.
- No dependency on RenderBuddy. The library only sees two render targets.

## Approaches
- **A. Draw once, band the finished colors.** Simplest, but can't tell shadow
  from dark paint.
- **B. Draw twice, lit and unlit. Chosen by Dan.** Comparing the two recovers
  the light, so bands are even across costume colors. Costs a second character
  draw and one extra call.

## Interface
```csharp
var celShade = new CelShade(graphics);            // in the Game constructor
celShade.LoadContent(spriteBatch, Content, GraphicsDevice);
celShade.Settings = CelShadeSettings.PresetSettings[0];

// each frame, after drawing the background
celShade.BeginDraw();    // draw characters normally
celShade.BeginUnlit();   // draw the same characters, white ambient, no lights
celShade.Draw(gameTime); // band, outline, composite
```
- `Resize()` and `Dispose()` stay as they are in Bloom.
- Call the three methods once per fighter for separate outlines, or once
  for everyone for a shared outline.
- Calling them out of order throws `InvalidOperationException`.
- Characters must be drawn with `BlendState.AlphaBlend`.
- The unlit pass with RenderBuddy: save the ambient color and lights, call
  `ClearLights()`, set `AmbientColor` to white, draw, then restore them.

`useTransparency` is removed: this effect always needs it. The constructor
always asks for `PreserveContents`, so the background survives target switches.

## Settings
| Setting | Meaning | Default |
|---|---|---|
| `Name` | Display name | |
| `Bands` | Number of light steps, minimum 2 | 3 |
| `AmbientLevel` | Light at or below this is in the darkest band. Match it to the game's ambient light | 0.35 |
| `ShadowBrightness` | How bright the darkest band is drawn | 0.35 |
| `OutlineWidth` | Pixels; 0 turns outlines off | 3 |
| `OutlineColor` | Ink color | Black |

Presets: Default, Two-Tone (2 bands), Soft (4 bands, lighter shadows),
Heavy Ink (2 bands, dark shadows, thick outline), Outline Only
(`ShadowBrightness` = 1, so every band is full brightness).

## Shader math
One pixel shader, one pass.

```
level  = sum(lit.rgb) / sum(unlit.rgb)          // how much light hit this pixel
t      = saturate((level - AmbientLevel) / (1 - AmbientLevel))
step   = min(floor(t * Bands), Bands - 1) / (Bands - 1)
banded = lerp(ShadowBrightness, 1, step)
color  = lit.rgb * (banded / level)             // keeps the light's tint
```
- `AmbientLevel` matters: ambient light never lets `level` reach 0, so without
  it the darkest of 3 bands would never appear.
- Near-black paint, where the division is meaningless, passes through as `lit`.
- Sprites with no normal map have `level` = 1, so they stay fully bright.
- Colored lights can leave a slight tint gradient inside a band.

Outline: take the highest alpha from 8 directions at the full width and 8 at
half width, then add ink where the character's own alpha falls short of it:
```
ink    = OutlineColor * max(highestNeighborAlpha - character.a, 0)
result = character + ink                        // premultiplied alpha
```
This keeps soft edges smooth, and puts no ink inside a faded character. It is meant for widths up to about 8 pixels.

## Render targets
- Two full-size targets, `lit` and `unlit`, cleared to transparent.
  Bloom's half-size targets go away.
- `BeginDraw` remembers the current targets and viewport and uses that viewport
  for both captures. `Draw` composites 1:1, then restores both. This keeps
  ResolutionBuddy letterboxing lined up.
- Targets are back buffer sized. Compositing into a target of another size is
  not supported.

## Rest of the repo
- Rewrite `CelShade.cs`, `CelShadeSettings.cs`, `Content/CelShade.fx`, the README
  and the package description.
- Example: remove the three bloom shaders and keep the background picture. Draw two
  overlapping normal-mapped characters with RenderBuddy and a light that follows
  the mouse. A cycles presets; Space toggles the effect.
- `Content/CelShade.fx` is the only copy; the example's content project links to it.
- The shader targets `ps_4_0` on DirectX, like RenderBuddy's, because the outline
  samples may not fit in `ps_4_0_level_9_1`.

## Done when
- Library, shader and example build.
- In the example, bands are flat and move with the light, dark and light costume
  colors band in the same places, each fighter has its own outline, and
  the background is unchanged.
- Resizing the window keeps everything aligned.

## Left to the builder
Example character art (generated in code is fine), exact preset values, and
private code structure.
