Shader "DuckDuckMoose/Sky"
{
    Properties
    {
        _Top ("Top", Vector) = (0.3, 0.6, 0.9, 1)
        _Bottom ("Bottom", Vector) = (0.8, 0.95, 1, 1)
        _Stars ("Stars", Float) = 0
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
            float4 _Top;
            float4 _Bottom;
            float _Stars;

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                o.world = mul(unity_ObjectToWorld, float4(v.pos, 1.0)).xyz;
                o.local = v.pos;
                o.normal = v.normal;
                o.color = v.color;
                o.data = v.data;
                o.pos = mul(unity_MatrixVP, float4(o.world, 1.0));
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                float3 rgb = lerp(_Bottom.rgb, _Top.rgb, smoothstep(0.1, 0.95, i.local.y + 0.5));
                float2 p = i.local.xy * float2(110.0, 62.0);
                float2 cell = floor(p);
                float pick = Hash(float3(cell, 3.0));
                float2 spot = float2(Hash(float3(cell, 5.0)), Hash(float3(cell, 9.0))) * 0.6 + 0.2;
                float star = step(0.93, pick) * smoothstep(0.13, 0.04, length(p - cell - spot));
                star *= 0.6 + 0.4 * sin(_DDMTime * 2.0 + pick * 900.0);
                return FinalColor(rgb + star * _Stars * 0.8, 1.0);
            }
            ENDHLSL
        }
    }
}
