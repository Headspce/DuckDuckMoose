// A sky all the way round, for levels where the camera can turn. The painting wraps once around the horizon.
Shader "DuckDuckMoose/Dome"
{
    Properties
    {
        _Painting ("Sky from the horizon up to straight overhead", 2D) = "white" {}
        _Tint ("Colour over it", Vector) = (1, 1, 1, 1)
        _Turn ("Which part of it is north, and how fast it drifts", Vector) = (0, 0.0004, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Background" "Queue" = "Background" }
        Pass
        {
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "DDM_Common.hlsl"
            Texture2D _Painting;
            SamplerState sampler_Painting;
            float4 _Tint;
            float4 _Turn;

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                o.world = mul(unity_ObjectToWorld, float4(v.pos, 1.0)).xyz;
                o.pos = mul(unity_MatrixVP, float4(o.world, 1.0));
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.world - _WorldSpaceCameraPos);
                float up = asin(clamp(d.y, -1.0, 1.0)) / 1.5707963;
                float2 uv = float2(atan2(d.x, d.z) / 6.2831853 + _Turn.x + _DDMTime * _Turn.y, clamp(up, 0.002, 0.995));
                // One level only, or a seam would show where the angle wraps around.
                float3 rgb = _Painting.SampleLevel(sampler_Painting, uv, 0.0).rgb * _Tint.rgb;
                rgb = lerp(rgb, _DDMHaze.rgb, 1.0 - smoothstep(-0.004, 0.05, up));
                return FinalColor(rgb, 1.0);
            }
            ENDHLSL
        }
    }
}
