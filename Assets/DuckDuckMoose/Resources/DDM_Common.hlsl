// Shared by every Duck Duck Moose shader.
// Uses no pipeline includes, so the same files work in the Built-in pipeline and in URP.
#ifndef DDM_COMMON
#define DDM_COMMON

float4x4 unity_ObjectToWorld;
float4x4 unity_MatrixVP;
float3 _WorldSpaceCameraPos;
float _DDMTime;

float4 _SunDir;      // direction the light travels
float4 _SunColor;
float4 _SkyColor;    // ambient from above
float4 _GroundColor; // ambient from below
float4 _Wind;        // xz = push, w = speed
float4 _Look;        // x = draw above the world, y = wave height, z = cloudiness, w = opacity

float4 _DDMHaze;      // the colour of the far distance, and how much of it there is
float4 _DDMHazeRange; // how far away it starts, and where it hides everything
float _DDMLite;       // 1 on phones: leaves out the finest layers of detail

float4 _Finish;      // x = detail repeats per unit, y = detail strength, z = sea level, w = light ripples below it

// Realistic surface detail, one slice per material. RG = slope, B = brightness, A = warmth, with half as neutral.
Texture2DArray _Detail;
SamplerState sampler_Detail;

struct Attributes
{
    float3 pos : POSITION;
    float3 normal : NORMAL;
    float4 color : COLOR;
    float2 data : TEXCOORD0; // x = how much wind or waves move this vertex, y = glow
    float4 shape : TEXCOORD1; // xyz = rounded-off normal for outlines, w = surface number, 0 for plain
};

struct Varyings
{
    float4 pos : SV_POSITION;
    float4 color : COLOR;
    float3 normal : TEXCOORD0;
    float3 world : TEXCOORD1;
    float3 local : TEXCOORD2;
    float2 data : TEXCOORD3;
    float3 localNormal : TEXCOORD4;
    float surface : TEXCOORD5;
    float3 toWorldX : TEXCOORD6;
    float3 toWorldY : TEXCOORD7;
    float3 toWorldZ : TEXCOORD8;
};

// Keep in step with Look.Wave in Look.cs, which floats the beach ball.
float WaveHeight(float2 p)
{
    return 0.5 * sin(p.x * 0.9 + _DDMTime * 1.3) + 0.5 * sin(p.y * 1.3 - _DDMTime * 1.1 + p.x * 0.4);
}

// Squeezes depth into a thin slice next to the camera. Things drawn this way still sort
// correctly against each other, but always appear in front of the diorama.
float4 LiftAboveWorld(float4 clip, float amount)
{
    float squeeze = lerp(1.0, 0.05, amount);
#if defined(SHADER_API_GLCORE) || defined(SHADER_API_GLES) || defined(SHADER_API_GLES3)
    clip.z = -clip.w + squeeze * (clip.z + clip.w);
#else
    clip.z = clip.w - squeeze * (clip.w - clip.z);
#endif
    return clip;
}

// Lights in the dark, for caves: a faint one around the player and the seven nearest gems. Off unless a level asks for it.
float _DDMDark;
float4 _DDMDim; // the little light there is everywhere
float4 _DDMLamp0, _DDMShine0;
float4 _DDMLamp1, _DDMShine1;
float4 _DDMLamp2, _DDMShine2;
float4 _DDMLamp3, _DDMShine3;
float4 _DDMLamp4, _DDMShine4;
float4 _DDMLamp5, _DDMShine5;
float4 _DDMLamp6, _DDMShine6;
float4 _DDMLamp7, _DDMShine7;

float3 Lamp(float3 world, float3 n, float4 lamp, float4 shine)
{
    float3 to = lamp.xyz - world;
    float far = saturate(1.0 - dot(to, to) / (lamp.w * lamp.w));
    // A little wraps around, so nothing turns its back on a light completely.
    float facing = 0.62 + 0.38 * dot(n, to) / max(length(to), 0.2);
    return shine.rgb * far * far * facing;
}

float3 Cavern(float3 rgb, float3 world, float3 n)
{
    if (_DDMDark < 0.5 || _Look.x > 0.5) return rgb;
    float3 light = _DDMDim.rgb + Lamp(world, n, _DDMLamp0, _DDMShine0);
    light += Lamp(world, n, _DDMLamp1, _DDMShine1); light += Lamp(world, n, _DDMLamp2, _DDMShine2); light += Lamp(world, n, _DDMLamp3, _DDMShine3); light += Lamp(world, n, _DDMLamp4, _DDMShine4); light += Lamp(world, n, _DDMLamp5, _DDMShine5); light += Lamp(world, n, _DDMLamp6, _DDMShine6); light += Lamp(world, n, _DDMLamp7, _DDMShine7);
    // Several lights together brighten without bleaching the colour out.
    return rgb * light / (1.0 + 0.38 * max(light.r, max(light.g, light.b)));
}

// Far things fade into the colour of the sky. Off unless a level asks for it.
float3 Hazed(float3 rgb, float3 world, float3 n)
{
    rgb = Cavern(rgb, world, n);
    float far = saturate((distance(world, _WorldSpaceCameraPos) - _DDMHazeRange.x) / max(_DDMHazeRange.y - _DDMHazeRange.x, 1.0));
    return lerp(rgb, _DDMHaze.rgb, far * (2.0 - far) * _DDMHaze.a);
}

float3 Hazed(float3 rgb, float3 world)
{
    return Hazed(rgb, world, float3(0.0, 0.0, 0.0));
}

Varyings TransformVertex(Attributes v)
{
    Varyings o;
    float3 world = mul(unity_ObjectToWorld, float4(v.pos, 1.0)).xyz;
    float3 normal = normalize(mul((float3x3)unity_ObjectToWorld, v.normal));

    if (_Look.y > 0.0)
    {
        float h = WaveHeight(world.xz);
        world.y += h * _Look.y * v.data.x;
        if (normal.y > 0.5)
        {
            float dx = WaveHeight(world.xz + float2(0.1, 0.0)) - h;
            float dz = WaveHeight(world.xz + float2(0.0, 0.1)) - h;
            normal = normalize(float3(-dx * _Look.y * 25.0, 1.0, -dz * _Look.y * 25.0));
        }
    }
    else
    {
        float gust = 0.6 + 0.5 * sin(_DDMTime * _Wind.w - world.x * 0.9 - world.z * 0.35)
                         + 0.2 * sin(_DDMTime * _Wind.w * 2.7 + world.x * 3.1 + world.z * 2.3);
        world.xz += _Wind.xz * v.data.x * gust;
        world.y -= length(_Wind.xz) * v.data.x * gust * 0.35;
    }

    o.world = world;
    o.local = v.pos;
    o.normal = normal;
    o.color = v.color;
    o.data = v.data;
    o.localNormal = v.normal;
    o.surface = v.shape.w;
    o.toWorldX = mul((float3x3)unity_ObjectToWorld, float3(1, 0, 0));
    o.toWorldY = mul((float3x3)unity_ObjectToWorld, float3(0, 1, 0));
    o.toWorldZ = mul((float3x3)unity_ObjectToWorld, float3(0, 0, 1));
    o.pos = LiftAboveWorld(mul(unity_MatrixVP, float4(world, 1.0)), _Look.x);
    return o;
}

float3 Shade(float3 albedo, float3 normal, float glow)
{
    float sun = saturate(dot(normal, -_SunDir.xyz) * 0.85 + 0.15);
    float3 ambient = lerp(_GroundColor.rgb, _SkyColor.rgb, normal.y * 0.5 + 0.5);
    return lerp(albedo * (ambient + _SunColor.rgb * sun), albedo, glow);
}

float4 Slice(float2 uv, float slice)
{
    return _Detail.Sample(sampler_Detail, float3(uv, slice));
}

// Natural materials in soft daylight: slope catches the sun, hollows stay dark, and colour drifts from warm to cool.
float3 ShadeSurface(Varyings i)
{
    float3 albedo = i.color.rgb;
    float3 n = normalize(i.normal);
    float textured = step(0.5, i.surface) * _Finish.y;
    float slice = max(floor(i.surface + 0.5) - 1.0, 0.0);

    // Project the detail from three sides, so nothing stretches on cliffs.
    float3 p = i.local * _Finish.x;
    float3 w = pow(abs(normalize(i.localNormal)), 5.0);
    w /= w.x + w.y + w.z;
    float4 x = Slice(p.zy, slice), y = Slice(p.xz, slice), z = Slice(p.xy, slice);
    float snowy = saturate(1.0 - i.color.a);
    float4 snow = y;
    if (_DDMLite < 0.5) snow = Slice(p.xz * 1.3, 4.0);
    float2 sx = x.rg * 2.0 - 1.0, sy = lerp(y.rg, snow.rg, snowy) * 2.0 - 1.0, sz = z.rg * 2.0 - 1.0;
    float3 slope = float3(0, sx.y, sx.x) * w.x + float3(sy.x, 0, sy.y) * w.y + float3(sz.x, sz.y, 0) * w.z;
    slope = i.toWorldX * slope.x + i.toWorldY * slope.y + i.toWorldZ * slope.z;
    n = normalize(n + slope * textured * lerp(0.9, 0.5, snowy));

    float2 toneWarm = lerp(x.ba * w.x + y.ba * w.y + z.ba * w.z, snow.ba, snowy) - 0.5;
    // The same material again, much larger, so the pattern never visibly repeats.
    float2 broad = float2(0.0, 0.0);
    if (_DDMLite < 0.5) broad = Slice(p.zy * 0.21, slice).ba * w.x + Slice(p.xz * 0.21, slice).ba * w.y + Slice(p.xy * 0.21, slice).ba * w.z - 0.5;
    else broad = Slice(p.xz * 0.21, slice).ba * w.y - 0.5 * w.y;
    toneWarm += broad * lerp(0.45, 0.1, snowy);
    // Dark grain and cracks turn a deep, richer shade of the material itself, never black.
    float deep = saturate(-toneWarm.x * 3.2) * textured, pale = saturate(toneWarm.x * 2.6) * textured;
    albedo = lerp(albedo, albedo * lerp(0.16, 0.62, albedo), deep);
    albedo = lerp(albedo, albedo * 1.12 + 0.07, pale);
    albedo *= 1.0 + toneWarm.y * textured * float3(0.45, 0.05, -0.5);

    // Light and shade sit in clear steps with soft joins, so shapes read at a glance.
    float facing = dot(n, -_SunDir.xyz), soft = saturate(facing * 0.9 + 0.1);
    float stepped = 0.3 * smoothstep(-0.04, 0.14, facing) + 0.45 * smoothstep(0.26, 0.46, facing) + 0.25 * smoothstep(0.64, 0.84, facing);
    float sun = lerp(soft, stepped, 0.45);
    float3 ambient = lerp(_GroundColor.rgb, _SkyColor.rgb, n.y * 0.5 + 0.5);
    float3 lit = albedo * (ambient * 0.8 + _SunColor.rgb * sun * 1.42);

    float under = saturate((_Finish.z - i.world.y) * 3.0) * _Finish.w * saturate(n.y);
    float web = min(Slice(i.world.xz * 0.33 + _DDMTime * 0.021, 5.0).b, Slice(i.world.xz * 0.41 - _DDMTime * 0.027, 5.0).b);
    lit += under * web * float3(0.9, 1.0, 0.85);

    if (_DDMDark < 0.5) return Hazed(lerp(lit, i.color.rgb, i.data.y), i.world);
    // What glows by itself needs no lamp.
    float far = saturate((distance(i.world, _WorldSpaceCameraPos) - _DDMHazeRange.x) / max(_DDMHazeRange.y - _DDMHazeRange.x, 1.0));
    return lerp(lerp(Cavern(lit, i.world, n), i.color.rgb, i.data.y), _DDMHaze.rgb, far * (2.0 - far) * _DDMHaze.a * step(_Look.x, 0.5));
}

// All colours here are authored as you see them. Linear projects need one conversion at the end.
float4 FinalColor(float3 rgb, float alpha)
{
    rgb = saturate(rgb);
#ifndef UNITY_COLORSPACE_GAMMA
    rgb = rgb * (rgb * (rgb * 0.305306011 + 0.682171111) + 0.012522878);
#endif
    return float4(rgb, alpha);
}

float Hash(float3 p)
{
    return frac(sin(dot(p, float3(127.1, 311.7, 74.7))) * 43758.5453);
}

float Noise(float3 p)
{
    float3 i = floor(p);
    float3 f = p - i;
    f = f * f * (3.0 - 2.0 * f);
    float a = lerp(lerp(Hash(i), Hash(i + float3(1, 0, 0)), f.x),
                   lerp(Hash(i + float3(0, 1, 0)), Hash(i + float3(1, 1, 0)), f.x), f.y);
    float b = lerp(lerp(Hash(i + float3(0, 0, 1)), Hash(i + float3(1, 0, 1)), f.x),
                   lerp(Hash(i + float3(0, 1, 1)), Hash(i + float3(1, 1, 1)), f.x), f.y);
    return lerp(a, b, f.z);
}
#endif
