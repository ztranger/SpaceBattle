// UI/Default for ships in battle. The vertex color carries effects instead of a tint:
//   r - enemy: recolors the painted hull to red, keeps grey metal as it is
//   g - hit flash: whitens the ship
//   a - opacity
// _Paint recolors the hull for the player's own ships. With _Icon on, for menus, the vertex
// color is a plain tint, as in UI/Default.
Shader "SpaceBattle/ShipSprite"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Paint ("Paint: sRGB color, amount", Vector) = (0, 0, 0, 0)
        _Icon ("Color is a tint", Float) = 0

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                half4 effects : COLOR;
                float2 uv : TEXCOORD0;
                float2 position : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            float4 _ClipRect;
            half4 _Paint;
            half _Icon;

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.effects = v.color;
                o.uv = v.uv;
                o.position = v.vertex.xy;
                return o;
            }

            // Works on the colors as painted (sRGB).
            half3 Repaint(half3 c, half3 hull)
            {
                half hi = max(c.r, max(c.g, c.b));
                half lo = min(c.r, min(c.g, c.b));
                half light = (hi + lo) * 0.5;
                half3 coat = light < 0.72 ? hull * (light / 0.72) : lerp(hull, half3(1, 1, 1), (light - 0.72) / 0.28);
                half painted = smoothstep(0.12, 0.35, (hi - lo) / max(hi, 0.001));
                return lerp(c, coat, painted);
            }

            half4 frag(v2f i) : SV_Target
            {
                half4 c = tex2D(_MainTex, i.uv);

                half enemy = i.effects.r * (1 - _Icon), flash = i.effects.g * (1 - _Icon);
                half3 hull = lerp(_Paint.rgb, half3(1.0, 0.27, 0.25), enemy);
                half amount = max(_Paint.a, enemy);

                #ifdef UNITY_COLORSPACE_GAMMA
                half3 coat = Repaint(c.rgb, hull);
                #else
                half3 coat = GammaToLinearSpace(Repaint(LinearToGammaSpace(c.rgb), hull));
                #endif

                c.rgb = lerp(c.rgb, coat, amount);
                c.rgb = lerp(c.rgb, half3(1, 1, 1), flash);
                c.rgb *= lerp(half3(1, 1, 1), i.effects.rgb, _Icon);
                c.a *= i.effects.a;

                #ifdef UNITY_UI_CLIP_RECT
                c.a *= UnityGet2DClipping(i.position, _ClipRect);
                #endif
                return c;
            }
            ENDCG
        }
    }
}
