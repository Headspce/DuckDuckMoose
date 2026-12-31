// A character: a pixel drawing on a cut-out sheet of paper.
Shader "DuckDuckMoose/Paper"
{
    Properties
    {
        _Sheet ("Drawings", 2D) = "white" {}
        _Frame ("Column, row, mirrored, bend", Vector) = (0, 3, 0, 0)
        _Grid ("Columns, rows, white outline", Vector) = (5, 4, 0, 0)
        _Lift ("In front of the world", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "DDM_Common.hlsl"
            Texture2D _Sheet;
            SamplerState sampler_Sheet;
            float4 _Frame;
            float4 _Grid;
            float _Lift;

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                float3 p = v.pos;
                p.z += _Frame.w * p.x * p.x; // the sheet curls as it moves
                o.world = mul(unity_ObjectToWorld, float4(p, 1.0)).xyz;
                o.local = v.pos;
                o.normal = normalize(mul((float3x3)unity_ObjectToWorld, float3(-2.0 * _Frame.w * p.x, 0.0, 1.0)));
                o.data = v.data;
                o.color = v.color;
                o.pos = LiftAboveWorld(mul(unity_MatrixVP, float4(o.world, 1.0)), _Lift);
                return o;
            }

            float4 Drawing(float2 uv)
            {
                return _Sheet.SampleLevel(sampler_Sheet, (_Frame.xy + clamp(uv, 0.002, 0.998)) / _Grid.xy, 0);
            }

            // Whether the drawing covers any of the four spots this far away.
            float Around(float2 uv, float2 off)
            {
                float2 other = float2(off.x, -off.y);
                return max(max(Drawing(uv + off).a, Drawing(uv - off).a), max(Drawing(uv + other).a, Drawing(uv - other).a));
            }

            float4 frag(Varyings i) : SV_Target
            {
                float2 uv = i.color.xy;
                uv.x = lerp(uv.x, 1.0 - uv.x, _Frame.z);
                float4 ink = Drawing(uv);
                // A thin rim of white paper around the drawing, never thinner than one dot on the screen.
                float2 rim = max(_Grid.zz, fwidth(uv));
                // Sixteen looks around the edge, so the rim stays even around legs, beaks and antlers.
                float near = max(max(Around(uv, float2(rim.x, 0)), Around(uv, float2(0, rim.y))), Around(uv, rim * 0.7));
                near = max(near, max(Around(uv, rim * float2(1.0, 0.5)), Around(uv, rim * float2(0.5, 1.0))));
                clip(max(ink.a, near) - 0.5);
                ink.rgb = lerp(float3(0.988, 0.976, 0.941), ink.rgb, step(0.5, ink.a));
                float3 view = normalize(_WorldSpaceCameraPos - i.world);
                float light = 0.72 + 0.28 * abs(dot(normalize(i.normal), view));
                // Inner layers are bare paper, which gives the sheet its edge.
                float3 rgb = lerp(ink.rgb, float3(0.86, 0.83, 0.76), i.data.y);
                return FinalColor(Cavern(rgb * light, i.world, float3(0.0, 0.0, 0.0)), 1.0);
            }
            ENDHLSL
        }
    }
}
