// The ocean block on the level select screen: real foam and ripples from photos, drifting on a see-through swell.
// Vertex colour is the water's own colour, with how close a rock is in alpha. The y of the first texture coordinate is 1 on the sides.
Shader "DuckDuckMoose/Water"
{
    Properties
    {
        _SunDir ("Sun direction", Vector) = (0.4, -0.8, 0.45, 0)
        _SunColor ("Sun colour", Vector) = (0.6, 0.6, 0.55, 1)
        _SkyColor ("Light from above", Vector) = (0.55, 0.58, 0.62, 1)
        _GroundColor ("Light from below", Vector) = (0.35, 0.33, 0.36, 1)
        _Photo ("Ripples, half grey is neutral", 2D) = "gray" {}
        _Foam ("Foam", 2D) = "black" {}
        _Look ("Unused, wave height, unused, opacity", Vector) = (0, 0.09, 0, 1)
        _Size ("Half width, half depth, bottom, unused", Vector) = (5.2, 4, -2, 0)
        _Ring0 ("Something floating: x, z, radius, strength", Vector) = (0, 0, 1, 0)
        _Ring1 ("Something floating", Vector) = (0, 0, 1, 0)
        _Ring2 ("Something floating", Vector) = (0, 0, 1, 0)
        _Ring3 ("Something floating", Vector) = (0, 0, 1, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "DDM_Common.hlsl"
            Texture2D _Photo;
            SamplerState sampler_Photo;
            Texture2D _Foam;
            SamplerState sampler_Foam;
            float4 _Size;
            float4 _Ring0;
            float4 _Ring1;
            float4 _Ring2;
            float4 _Ring3;

            Varyings vert(Attributes v) { return TransformVertex(v); }

            float Ripple(float2 p) { return _Photo.Sample(sampler_Photo, p).g; }
            float Lace(float2 p) { return _Foam.Sample(sampler_Foam, p).g; }

            // Rings that spread from something floating, thinning as they go.
            float Rings(float2 p, float4 at)
            {
                float d = length(p - at.xy), sum = 0.0;
                for (int k = 0; k < 2; k++)
                {
                    float age = frac(_DDMTime * 0.22 + k * 0.5 + at.x);
                    float r = at.z * (1.0 + age * 0.75);
                    sum += smoothstep(0.075, 0.0, abs(d - r)) * (1.0 - age) * smoothstep(0.0, 0.15, age);
                }
                return sum * at.w;
            }

            float4 frag(Varyings i) : SV_Target
            {
                float t = _DDMTime;
                float2 p = i.local.xz;
                float3 view = normalize(_WorldSpaceCameraPos - i.world);
                if (i.data.y > 0.5)
                {
                    // Sides: looking into the swell, lighter near the top, with shafts of sun reaching down.
                    float2 along = float2(p.x + p.y, i.local.y);
                    float r = Ripple(along * float2(0.13, 0.42) + float2(t * 0.012, 0.0)) + Ripple(along * float2(0.21, 0.7) - float2(t * 0.017, 0.3));
                    float down = saturate(i.local.y / _Size.z);
                    float shaft = Noise(float3(along.x * 1.4 - i.local.y * 0.8 + t * 0.12, t * 0.2, 2.0)) * (1.0 - down);
                    float3 rgb = i.color.rgb * (0.62 + (r - 0.5) * 0.75) + shaft * float3(0.10, 0.17, 0.15);
                    float crest = smoothstep(0.10, 0.0, -i.local.y + 0.03 * sin(along.x * 5.0 + t * 1.5));
                    rgb = lerp(rgb, float3(0.93, 0.99, 1.0), crest * 0.75);
                    return FinalColor(rgb, lerp(0.74, 0.95, down) * _Look.w);
                }

                float2 sway = float2(sin(p.y * 0.8 + t * 0.5), cos(p.x * 0.7 + t * 0.43)) * 0.10;
                float r1 = Ripple(p * 0.21 + t * float2(0.012, 0.008)), r2 = Ripple(p.yx * 0.33 - t * float2(0.015, 0.011));
                float2 slope = float2(r1 - 0.5, r2 - 0.5);
                float3 n = normalize(i.normal + float3(slope.x, 0.0, slope.y) * 0.9);

                float lace = Lace((p + sway) * 0.125 + t * float2(0.006, 0.004)) * 0.75 + Lace((p.yx - sway) * 0.21 - t * float2(0.005, 0.008)) * 0.45;
                float blotch = Noise(float3(p * 0.45 + 3.0, t * 0.05));
                float foam = smoothstep(0.45, 1.05, lace + blotch * 0.45 - 0.2) * 0.75;

                // Swash climbs the rocks and slides back.
                float shore = i.color.a, breath = 0.10 * sin(t * 0.9 + p.x * 1.3 + p.y * 0.9);
                foam = max(foam, smoothstep(0.52, 0.80, shore + breath + (lace - 0.4) * 0.30) * 0.95);
                foam = max(foam, smoothstep(0.045, 0.0, abs(shore + breath - 0.40)) * 0.40 * (0.4 + lace));
                float2 rim = _Size.xy - abs(p);
                foam = max(foam, smoothstep(0.13, 0.02, min(rim.x, rim.y) + (lace - 0.5) * 0.08) * 0.75);
                float rings = Rings(p, _Ring0) + Rings(p, _Ring1) + Rings(p, _Ring2) + Rings(p, _Ring3);
                foam = saturate(foam + rings * 0.7);

                float3 rgb = i.color.rgb * (0.72 + (r1 + r2 - 1.0) * 0.9 + 0.25);
                rgb = lerp(rgb, float3(0.42, 0.86, 0.82), saturate(shore * 0.9));
                float edge = 0.04 + 0.96 * pow(1.0 - saturate(dot(n, view)), 4.0);
                rgb = lerp(rgb, float3(0.86, 0.94, 1.0), saturate(edge * 1.6));
                float glint = pow(saturate(dot(reflect(-view, n), normalize(-_SunDir.xyz * float3(1.0, 1.0, -1.0)))), 60.0);
                rgb = lerp(rgb, float3(0.97, 0.99, 1.0), foam) + glint * 0.55;
                return FinalColor(rgb, saturate(0.60 + foam * 0.4 + edge * 0.5 + glint) * _Look.w);
            }
            ENDHLSL
        }
    }
}
