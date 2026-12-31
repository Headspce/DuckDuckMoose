// See-through things: the ocean cube, the cloudy puck bottoms, smoke, meteor tails and wind.
Shader "DuckDuckMoose/Glass"
{
    Properties
    {
        _SunDir ("Sun direction", Vector) = (0.4, -0.8, 0.45, 0)
        _SunColor ("Sun colour", Vector) = (0.6, 0.6, 0.55, 1)
        _SkyColor ("Light from above", Vector) = (0.55, 0.58, 0.62, 1)
        _GroundColor ("Light from below", Vector) = (0.35, 0.33, 0.36, 1)
        _Wind ("Wind", Vector) = (0, 0, 0, 1)
        _Look ("Above world, waves, clouds, opacity", Vector) = (0, 0, 0, 1)
        _Finish ("Detail scale, detail strength, sea level, light ripples", Vector) = (0.4, 1, -100, 0)
        _Detail ("Surface detail", 2DArray) = "" {}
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

            Varyings vert(Attributes v) { return TransformVertex(v); }

            float4 frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normal);
                float3 view = normalize(_WorldSpaceCameraPos - i.world);
                float3 rgb = Shade(i.color.rgb, n, i.data.y);
                float alpha = i.color.a;

                if (_Look.z > 0.0) // milky swirls
                {
                    float3 p = i.local * 5.5 + float3(0.0, _DDMTime * 0.25, _DDMTime * 0.12);
                    float mist = Noise(p) * 0.65 + Noise(p * 2.3) * 0.35;
                    mist = smoothstep(0.3, 0.75, mist) * _Look.z;
                    rgb = lerp(rgb, float3(1.0, 0.86, 0.85), mist * 0.55);
                    alpha = saturate(alpha + mist * 0.3);
                }

                float4 ripple1 = Slice(i.world.xz * 0.23 + _DDMTime * float2(0.02, 0.013), 5.0);
                float4 ripple2 = Slice(i.world.zx * 0.37 - _DDMTime * float2(0.017, 0.024), 5.0);
                if (_Look.y > 0.0) // ocean
                {
                    float top = step(0.5, n.y);
                    float2 slope = (ripple1.rg + ripple2.rg - 1.0) * top;
                    n = normalize(n + float3(slope.x, 0.0, slope.y) * 1.5);
                    float edge = 0.04 + 0.96 * pow(1.0 - saturate(dot(n, view)), 4.0);
                    float3 mirror = reflect(-view, n);
                    float glint = pow(saturate(dot(mirror, -_SunDir.xyz)), 90.0);
                    float foam = smoothstep(0.55, 0.95, min(ripple1.b, ripple2.b) * 1.6) * top;
                    float3 sky = lerp(float3(0.78, 0.93, 1.0), float3(0.3, 0.62, 0.9), saturate(mirror.y));
                    rgb *= 1.0 + dot(slope, float2(-0.9, -0.7)); // facets catch the light
                    rgb = lerp(rgb, sky, saturate(edge * 1.4));
                    rgb += glint * 1.2 + foam * 0.35;
                    alpha = saturate(alpha + edge * 0.6 + glint + foam * 0.3);
                }
                return FinalColor(Hazed(rgb, i.world), alpha * _Look.w);
            }
            ENDHLSL
        }
    }
}
