// Flattens a mesh onto the top of its block, away from the sun. Needs no scene lights.
Shader "DuckDuckMoose/Shadow"
{
    Properties
    {
        _SunDir ("Sun direction", Vector) = (0.4, -0.8, 0.45, 0)
        _Tint ("Shadow colour", Vector) = (0, 0, 0, 0.3)
        _Area ("Block min x, min z, max x, max z", Vector) = (-5, -4, 5, 4)
        _Look ("Unused, height of the ground", Vector) = (0, 0, 0, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "AlphaTest+20" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            Offset -1, -1
            Stencil { Ref 1 Comp NotEqual Pass Replace }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "DDM_Common.hlsl"
            float4 _Tint;
            float4 _Area;

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                float3 world = mul(unity_ObjectToWorld, float4(v.pos, 1.0)).xyz;
                float height = max(world.y - _Look.y, 0.0);
                world.xz += _SunDir.xz * (height / max(-_SunDir.y, 0.05));
                world.y = _Look.y;
                o.world = world;
                o.local = v.pos;
                o.normal = float3(0, 1, 0);
                o.color = v.color;
                o.data = v.data;
                o.pos = mul(unity_MatrixVP, float4(world, 1.0));
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                float2 inside = min(i.world.xz - _Area.xy, _Area.zw - i.world.xz);
                clip(min(inside.x, inside.y));
                return FinalColor(_Tint.rgb, _Tint.a);
            }
            ENDHLSL
        }
    }
}
