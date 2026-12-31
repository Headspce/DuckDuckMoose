// The hand-sketched lettering, arrows and buttons. The picture's brightness goes from pen to paper, and its alpha cuts out the shape.
Shader "DuckDuckMoose/Sketch"
{
    Properties
    {
        _Letters ("Sheet of letters", 2D) = "white" {}
        _Look ("Above world, unused, how solid the paper is, opacity", Vector) = (1, 0, 0.8, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "DDM_Common.hlsl"
            Texture2D _Letters;
            SamplerState sampler_Letters;

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                o.color = v.color;
                o.data = v.data;
                o.pos = LiftAboveWorld(mul(unity_MatrixVP, mul(unity_ObjectToWorld, float4(v.pos, 1.0))), 1.0);
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                float4 letter = _Letters.Sample(sampler_Letters, i.data);
                float paper = smoothstep(0.05, 0.95, letter.r);
                float3 rgb = lerp(float3(0.045, 0.05, 0.07), i.color.rgb, paper);
                return FinalColor(rgb, letter.a * i.color.a * _Look.w * lerp(1.0, _Look.z, paper));
            }
            ENDHLSL
        }
    }
}
