// Soft particles for the battle canvas. Each quad carries a signed distance
// coordinate. The extra X offset selects a shock front instead of a soft spot.
Shader "SpaceBattle/BattleGlow"
{
    Properties
    {
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Destination blend", Float) = 1
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha [_DstBlend]
        ColorMask RGB

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct Vertex
            {
                float4 position : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Fragment
            {
                float4 position : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            Fragment vert(Vertex v)
            {
                Fragment o;
                o.position = UnityObjectToClipPos(v.position);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            half4 frag(Fragment i) : SV_Target
            {
                bool ring = i.uv.x > 2.0;
                float2 p = i.uv - float2(ring ? 4.0 : 0.0, 0.0);
                float r = length(p);
                float intensity = saturate(1.0 - r);
                intensity *= intensity;
                if (ring)
                {
                    float d = abs(r - 0.86);
                    float width = max(0.018, fwidth(r));
                    intensity = 0.7 * saturate(1.0 - d / width) + 0.3 * saturate(1.0 - d * 8.0);
                }
                return half4(i.color.rgb, i.color.a * intensity);
            }
            ENDCG
        }
    }
}
