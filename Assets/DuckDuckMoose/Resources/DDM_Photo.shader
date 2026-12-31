// Anything covered with a real photo, projected from three sides so nothing stretches. The mesh gives the colour.
// Tall rocks can melt into cloud at the foot. Draw those after the cloud they stand in.
Shader "DuckDuckMoose/Photo"
{
    Properties
    {
        _SunDir ("Sun direction", Vector) = (0.4, -0.8, 0.45, 0)
        _SunColor ("Sun colour", Vector) = (0.6, 0.6, 0.55, 1)
        _SkyColor ("Light from above", Vector) = (0.55, 0.58, 0.62, 1)
        _GroundColor ("Light from below", Vector) = (0.35, 0.33, 0.36, 1)
        _Photo ("Photo, half grey is neutral", 2D) = "gray" {}
        _Finish ("Repeats across per unit, repeats up per unit, strength, relief", Vector) = (0.4, 0.3, 1, 1)
        _Fog ("Colour of the cloud", Vector) = (0.9, 0.93, 0.97, 1)
        [Enum(Off, 0, Front, 1, Back, 2)] _Cull ("Hide faces", Float) = 2
        _FogHeight ("Height where it starts, height where it hides everything", Vector) = (-100, -200, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-105" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "DDM_Common.hlsl"
            Texture2D _Photo;
            SamplerState sampler_Photo;
            float4 _Fog;
            float4 _FogHeight;

            Varyings vert(Attributes v) { return TransformVertex(v); }

            float3 Cover(float2 uv) { return _Photo.Sample(sampler_Photo, uv).rgb; }
            float Rock(float2 uv) { return Cover(uv).g; }

            float4 frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normal);
                float2 size = _Finish.xy;
                float2 side = i.local.zy * size, front = i.local.xy * size + 0.37, top = i.local.xz * size.xx;
                float3 w = pow(abs(normalize(i.localNormal)), 4.0);
                w /= w.x + w.y + w.z;
                float3 ca = Cover(side), cb = Cover(front), cc = Cover(top);
                float a = ca.g, b = cb.g, c = cc.g;
                float3 tone = ca * w.x + cb * w.z + cc * w.y;

                // Brighter parts of the photo stand proud, so cracks catch the light.
                const float step1 = 0.006;
                float2 slopeA = float2(Rock(side + float2(step1, 0.0)), Rock(side + float2(0.0, step1))) - a;
                float2 slopeB = float2(Rock(front + float2(step1, 0.0)), Rock(front + float2(0.0, step1))) - b;
                float2 slopeC = float2(Rock(top + float2(step1, 0.0)), Rock(top + float2(0.0, step1))) - c;
                n = normalize(n - _Finish.w * (float3(0.0, slopeA.y, slopeA.x) * w.x + float3(slopeB.x, slopeB.y, 0.0) * w.z + float3(slopeC.x, 0.0, slopeC.y) * w.y) * 2.2);

                float3 rgb = i.color.rgb * lerp(float3(1.0, 1.0, 1.0), tone * 2.0, _Finish.z);
                float sun = saturate(dot(n, -_SunDir.xyz) * 1.05 + 0.02);
                rgb *= lerp(_GroundColor.rgb, _SkyColor.rgb, n.y * 0.5 + 0.5) * 0.85 + _SunColor.rgb * sun * 1.5;
                float drift = Noise(float3(i.world.xz * 0.9, _DDMTime * 0.1)) * 0.7 - 0.35;
                float fog = smoothstep(_FogHeight.x, _FogHeight.y, i.world.y + drift);
                float solid = 1.0 - smoothstep(0.35, 1.0, fog);
                clip(solid - 0.02);
                rgb = lerp(rgb, i.color.rgb, i.data.y);
                return FinalColor(Hazed(lerp(rgb, _Fog.rgb, fog * 0.75), i.world, n), solid);
            }
            ENDHLSL
        }
    }
}
