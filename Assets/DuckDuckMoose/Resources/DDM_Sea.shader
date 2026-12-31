// Cartoon sea for the beach levels: flat bands of colour, foam rings, and waves that never stop rolling in.
// Vertex colour: r = how much the waves move it, g = depth of the colour, a = how solid it is.
// data.x = distance out from the shoreline, data.y = 1 for the thin sheet of water that washes over the sand.
Shader "DuckDuckMoose/Sea"
{
    Properties
    {
        _SunDir ("Sun direction", Vector) = (0.4, -0.8, 0.45, 0)
        _SunColor ("Sun colour", Vector) = (0.6, 0.6, 0.55, 1)
        _SkyColor ("Light from above", Vector) = (0.55, 0.58, 0.62, 1)
        _GroundColor ("Light from below", Vector) = (0.35, 0.33, 0.36, 1)
        _Finish ("Unused here", Vector) = (0.4, 1, -100, 0)
        _Roll ("Wave gap, speed, height, reach up the sand", Vector) = (6.5, 1.75, 0.34, 1.6)
        _Bay ("1 when the waves follow a curved shore", Vector) = (0, 0, 0, 0)
        _Shallow ("Shallow colour", Vector) = (0.36, 0.88, 0.82, 1)
        _Middle ("Middle colour", Vector) = (0.12, 0.66, 0.87, 1)
        _Deep ("Deep colour", Vector) = (0.05, 0.44, 0.80, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "DDM_Common.hlsl"

            float4 _Roll;
            float4 _Bay;
            float4 _Shallow;
            float4 _Middle;
            float4 _Deep;

            // Counts waves going out to sea. Whole numbers are crests, and they slide toward the beach.
            float WaveCount(float2 p, float shore)
            {
                float bend = 0.55 * sin(p.x * 0.19 + _DDMTime * 0.07) + 0.3 * sin(p.x * 0.47 - _DDMTime * 0.11);
                return (lerp(p.y, shore, _Bay.x) + bend + _DDMTime * _Roll.y) / _Roll.x;
            }

            // Steep on the side facing the beach, long and smooth behind.
            float WaveShape(float along)
            {
                float behind = saturate(1.0 - along / 0.5);
                return max(behind * behind, smoothstep(0.87, 1.0, along));
            }

            // Waves grow as they come in, then spill out on the sand.
            float WaveSize(float shore)
            {
                return smoothstep(-0.2, 2.6, shore) * lerp(1.0, 0.4, smoothstep(7.0, 26.0, shore));
            }

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 world = mul(unity_ObjectToWorld, float4(v.pos, 1.0)).xyz;
                float along = frac(WaveCount(world.xz, v.data.x));
                float swell = WaveHeight(world.xz) * 0.04 * saturate(v.color.g * 20.0);
                world.y += (WaveShape(along) * WaveSize(v.data.x) * _Roll.z * v.color.r + swell) * (1.0 - v.data.y);
                o.world = world;
                o.local = v.pos;
                o.normal = v.normal;
                o.color = v.color;
                o.data = v.data;
                o.localNormal = v.normal;
                o.surface = 0.0;
                o.toWorldX = float3(1, 0, 0);
                o.toWorldY = float3(0, 1, 0);
                o.toWorldZ = float3(0, 0, 1);
                o.pos = mul(unity_MatrixVP, float4(world, 1.0));
                return o;
            }

            // 1 on phones, which leave out two of the three layers of foam.
            float _DDMLite;

            float2 Scatter(float2 cell)
            {
                float2 h = frac(sin(float2(dot(cell, float2(127.1, 311.7)), dot(cell, float2(269.5, 183.3)))) * 43758.5453);
                return 0.5 + 0.38 * sin(_DDMTime * 0.55 + h * 6.2831);
            }

            // How far it is to the edge between two foam cells: thin rounded rings when drawn as a line.
            float Rings(float2 p)
            {
                float2 cell = floor(p), f = p - cell;
                float first = 8.0, second = 8.0, third = 8.0;
                for (int y = -1; y <= 1; y++)
                {
                    for (int x = -1; x <= 1; x++)
                    {
                        float2 to = float2(x, y);
                        float2 d = to + Scatter(cell + to) - f;
                        float apart = dot(d, d);
                        if (apart < first) { third = second; second = first; first = apart; }
                        else if (apart < second) { third = second; second = apart; }
                        else if (apart < third) third = apart;
                    }
                }
                // Taking the third cell in as well rounds off the corners, so the gaps read as pockets.
                float toSecond = sqrt(second) - sqrt(first), toThird = sqrt(third) - sqrt(first);
                return 1.0 / (1.0 / max(toSecond, 0.001) + 1.0 / max(toThird, 0.001));
            }

            float4 Swash(Varyings i)
            {
                float shore = i.data.x;
                // The moment each wave reaches this stretch of beach sends one sheet of water up the sand.
                float2 line0 = float2(i.world.x, i.world.z - shore);
                float since = frac(WaveCount(line0, 0.0));
                float run = smoothstep(0.0, 0.3, since) * (1.0 - smoothstep(0.34, 0.98, since));
                float uneven = Noise(float3(i.world.x * 0.55, floor(WaveCount(line0, 0.0)) * 3.7, 0.0));
                float reach = _Roll.w * i.color.r * (0.55 + 0.6 * uneven);
                float scallop = 0.12 * sin(i.world.x * 2.3 + uneven * 9.0) + 0.06 * sin(i.world.x * 5.1);
                float edge = lerp(1.1, -reach, run) + scallop * run;
                float inside = shore - edge;

                float lace = 1.0 - smoothstep(0.08, 0.16, Rings(i.world.xz * 1.5));
                float lip = step(0.0, inside) * (1.0 - smoothstep(0.13, 0.2, inside));
                float foam = saturate(lip + lace * step(0.0, inside) * (1.0 - smoothstep(0.3, 1.5, inside)));
                float water = step(0.0, inside);
                float wet = step(-reach - 0.1 + scallop, shore) * (1.0 - smoothstep(0.55, 1.0, since)) * step(0.2, since);
                float3 rgb = lerp(float3(0.42, 0.3, 0.17), _Shallow.rgb, water);
                float alpha = lerp(wet * 0.26, 0.42, water);
                rgb = lerp(rgb, float3(1.0, 1.0, 0.97), foam);
                alpha = max(alpha, foam * 0.95) * (1.0 - smoothstep(1.1, 1.7, shore));
                return FinalColor(rgb, alpha);
            }

            float4 frag(Varyings i) : SV_Target
            {
                if (i.data.y > 0.5) return Swash(i);

                float away = length(_WorldSpaceCameraPos - i.world);
                float nearby = 1.0 - smoothstep(34.0, 62.0, away);
                float2 p = i.world.xz;
                float count = WaveCount(p, i.data.x), along = frac(count), top = step(0.5, i.normal.y);
                float strength = WaveSize(i.data.x) * i.color.r;

                // Three flat bands of colour with wandering edges.
                float depth = i.color.g + (Noise(float3(p * 0.22, _DDMTime * 0.08)) - 0.5) * 0.12;
                float3 rgb = lerp(_Shallow.rgb, _Middle.rgb, smoothstep(0.3, 0.325, depth));
                rgb = lerp(rgb, _Deep.rgb, smoothstep(0.62, 0.645, depth));

                // Foam rings that drift in loose patches, with a darker copy underneath them.
                float2 drift = p * float2(0.42, 0.5) + 0.12 * sin(p.yx * 1.3 + _DDMTime * 0.5);
                float patches = smoothstep(0.42, 0.58, Noise(float3(p * 0.13 + 7.0, _DDMTime * 0.06)));
                float shadow = 0.0, trail = 0.0;
                if (_DDMLite < 0.5) shadow = 1.0 - smoothstep(0.07, 0.1, Rings(drift + float2(0.05, 0.12)));
                float ring = 1.0 - smoothstep(0.045, 0.075, Rings(drift));
                rgb *= 1.0 - 0.13 * shadow * nearby * top * (1.0 - i.color.b);
                float foam = ring * patches * nearby * 0.85 * (1.0 - i.color.b); // blue marks a still pond

                // The waves: a bright face, a thick white crest, and torn foam trailing behind it.
                float face = smoothstep(0.8, 0.86, along) * strength;
                rgb = lerp(rgb, lerp(_Shallow.rgb, float3(0.75, 1.0, 0.95), 0.35), face * 0.75);
                float ragged = Noise(float3(p.x * 0.8, floor(count) * 5.0, _DDMTime * 0.35));
                float closeIn = 1.0 - smoothstep(4.0, 24.0, i.data.x);
                // Far out only the tallest parts of a crest break.
                float breaks = smoothstep(0.0, 0.12, ragged - lerp(0.62, 0.05, closeIn));
                float width = lerp(0.03, 0.11, closeIn) * (0.6 + 0.8 * ragged);
                float crest = max(smoothstep(0.945, 0.96, along), 1.0 - smoothstep(width, width + 0.015, along)) * breaks;
                if (_DDMLite < 0.5) trail = (1.0 - smoothstep(0.08, 0.17, Rings(p * float2(0.95, 0.8)))) * step(along, 0.42) * smoothstep(0.42, 0.12, along) * closeIn;
                foam = max(foam, saturate(crest + trail) * saturate(strength * 1.6));
                foam *= top;

                float alpha = i.color.a;
                if (top < 0.5) // the glassy cut face at the front
                {
                    rgb = lerp(_Deep.rgb * 0.8, _Middle.rgb, smoothstep(-2.0, -0.3, i.world.y));
                }
                rgb = lerp(rgb, float3(1.0, 1.0, 0.98), foam);
                alpha = saturate(max(alpha + face * 0.2, foam * 0.96));
                return FinalColor(Hazed(rgb, i.world), alpha);
            }
            ENDHLSL
        }
    }
}
