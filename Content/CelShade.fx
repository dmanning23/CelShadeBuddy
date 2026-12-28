#if OPENGL
#define SV_POSITION POSITION
#define VS_SHADERMODEL vs_3_0
#define PS_SHADERMODEL ps_3_0
#else
#define VS_SHADERMODEL vs_4_0
#define PS_SHADERMODEL ps_4_0
#endif

// Turns smooth lighting into flat steps of light, and draws an ink outline.
//
// The game draws its characters twice:
//   lit   - the normal way, with all the lights on
//   unlit - only the paint, as if a plain white light hit everything evenly
// Comparing the two pictures tells us how much light hit each pixel, no matter
// what color it is painted.
//
// All colors here are premultiplied: rgb has already been multiplied by alpha.

// The lit picture. SpriteBatch puts the texture it draws in slot 0.
sampler LitSampler : register(s0);

// The unlit picture.
sampler UnlitSampler : register(s1)
{
	Texture = (UnlitTexture);
	Filter = Linear;
	AddressU = clamp;
	AddressV = clamp;
};

float2 TexelSize;		// The size of one pixel, in texture coordinates.

float Bands;			// How many steps of light there are. At least 2.
float AmbientLevel;		// Light at or below this gets the darkest band. Less than 1.
float ShadowBrightness;	// How bright the darkest band is drawn, 0 to 1.

float OutlineWidth;		// In pixels.
float4 OutlineColor;	// Premultiplied. Transparent when outlines are off.

// Below this, a color is too close to black to divide by.
static const float NearlyBlack = 0.01;

// Eight evenly spaced directions, each one unit long. 0.7071 is sqrt(1/2).
static const float2 Directions[8] =
{
	float2(1, 0), float2(0.7071, 0.7071), float2(0, 1), float2(-0.7071, 0.7071),
	float2(-1, 0), float2(-0.7071, -0.7071), float2(0, -1), float2(0.7071, -0.7071)
};

// Replaces the smooth light on a pixel with a flat step of light, rounding down.
float3 BandLight(float3 lit, float3 unlit)
{
	float litSum = lit.r + lit.g + lit.b;
	float unlitSum = unlit.r + unlit.g + unlit.b;

	// 1. How much light hit this pixel? The lit color is the paint multiplied by
	//    the light, so dividing by the paint leaves just the light.
	//    0 is no light, 1 is fully lit, and several lights can add up to more.
	float level = litSum / max(unlitSum, NearlyBlack);

	// 2. Stretch the useful range to 0..1. Ambient light means nothing in the game
	//    is ever darker than AmbientLevel, so that is where 0 goes.
	float t = saturate((level - AmbientLevel) / (1 - AmbientLevel));

	// 3. Cut that range into equal slices and round down to the slice we are in.
	//    With 3 bands: 0 to 0.33 is slice 0, 0.33 to 0.67 is slice 1, the rest is
	//    slice 2. (min is there because t = 1 would land in a slice too many.)
	//    Then divide, so the slices 0, 1, 2 become 0, 0.5, 1.
	float bandStep = min(floor(t * Bands), Bands - 1) / (Bands - 1);

	// 4. Every pixel in a slice gets the same brightness: ShadowBrightness in the
	//    darkest slice, full brightness in the top one, evenly spaced in between.
	float banded = lerp(ShadowBrightness, 1, bandStep);

	// 5. Swap the old brightness for the banded one. Dividing by level takes the
	//    smooth light out and multiplying by banded puts the flat light in. Starting
	//    from the lit color, not the paint, keeps the tint of colored lights.
	float3 color = lit * (banded / max(level, NearlyBlack));

	// No light at all means there is no tint to keep, so start from the paint.
	if (level < NearlyBlack)
	{
		color = unlit * banded;
	}

	// Black paint looks the same in any light, so leave it alone.
	if (unlitSum < NearlyBlack)
	{
		color = lit;
	}

	return color;
}

// Looks at the 16 spots around a pixel and returns the highest alpha found there.
// Alpha is 1 on a character and 0 off it, so the answer means "is a character
// within reach of the outline?"
float HighestNeighborAlpha(float2 texCoord)
{
	float highest = 0;

	[unroll]
	for (int i = 0; i < 8; i++)
	{
		// The far ring sits at the outline's edge. The near ring, at half the
		// distance, catches thin shapes that the far ring would jump over.
		float2 offset = Directions[i] * OutlineWidth * TexelSize;
		float farAlpha = saturate(tex2D(LitSampler, texCoord + offset).a);
		float nearAlpha = saturate(tex2D(LitSampler, texCoord + offset * 0.5).a);

		highest = max(highest, max(farAlpha, nearAlpha));
	}

	return highest;
}

float4 main(float4 position : SV_POSITION, float4 tint : COLOR0, float2 texCoord : TEXCOORD0) : COLOR0
{
	float4 lit = tex2D(LitSampler, texCoord);
	float3 unlit = tex2D(UnlitSampler, texCoord).rgb;

	// The pictures can hold values above 1, which is right for light. But alpha
	// above 1 (glows drawn on top of a character add it up) means nothing, so
	// alpha is always limited with saturate.
	float alpha = saturate(lit.a);

	// A premultiplied color brighter than its alpha would glow, so limit it.
	float3 color = min(BandLight(lit.rgb, unlit), alpha);
	float4 character = float4(color, alpha);

	// The outline is the character's shape, grown by OutlineWidth and filled with
	// ink. Ink only makes up the difference between this pixel's alpha and the
	// highest alpha nearby. Just outside a solid character that is 1 - 0, so the
	// ink is solid. Inside it is 1 - 1, so there is none. On a soft edge the two
	// blend smoothly. A faded character has the same alpha all over, so it gets no
	// ink inside either, and its outline is as faded as it is.
	float4 ink = OutlineColor * max(HighestNeighborAlpha(texCoord) - alpha, 0);

	return character + ink;
}

technique CelShade
{
	pass Pass1
	{
		PixelShader = compile PS_SHADERMODEL main();
	}
}
