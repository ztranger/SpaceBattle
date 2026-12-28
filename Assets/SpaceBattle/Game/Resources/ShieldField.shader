Shader "SpaceBattle/ShieldField"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One One
        ColorMask RGB

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 p : TEXCOORD0;
                half4 effect : COLOR;
            };

            Varyings vert(float4 vertex : POSITION, float2 uv : TEXCOORD0, half4 color : COLOR)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(vertex);
                o.p = uv * 1.18;
                o.effect = color;
                return o;
            }

            // Closest cell centre in two staggered rectangular lattices.
            float hexEdge(float2 uv, out float2 cell)
            {
                float2 period = float2(1.0, 1.73205);
                float2 a = (frac(uv / period + .5) - .5) * period;
                float2 b = (frac(uv / period) - .5) * period;
                float2 h = dot(a,a) < dot(b,b) ? a : b;
                cell = uv - h;
                h = abs(h);
                return .5 - max(h.x, dot(h, float2(.5, .866025)));
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 p = i.p;
                float t = 1.0 - i.effect.a;
                float rupture = i.effect.g;
                float shell = 1.0 - i.effect.b;
                float r = length(p);
                float aa = max(.012, fwidth(r));
                float inside = 1.0 - smoothstep(1.0-aa, 1.0+aa, r);
                float rim = abs(1.0-r);
                float edge = 1.0 - smoothstep(.0, .018 + aa, rim);
                float halo = saturate(1.0 - rim * 5.7);

                // Project the hexes onto a dome, compressing cells near its rim.
                float2 cell;
                float dist = hexEdge(p * (3.15 + 1.1 * r*r), cell);
                float grid = 1.0 - smoothstep(.01,.055 + aa * 1.6,dist);
                float seed = frac(dot(cell, float2(.317,.137)) + dot(cell,cell) * .057);

                // Distance from the point of contact over a flattened dome.
                // The second crest trails the first and bends around the silhouette.
                float z = sqrt(saturate(1.0 - dot(p,p)));
                float d = length(float3(p - float2(1,0), .71 * z));
                float wave = d - (2.65 * t + .04);
                float crest = 1.0 - smoothstep(.01, .074 + aa, abs(wave));
                float wake = saturate(1.0 - abs(wave) * 3.2);
                float echo = 1.0 - smoothstep(.0,.06 + aa,abs(wave + .34));
                float spot = saturate(1.0 - 1.35 * length(p - float2(1,0))) * saturate(1.0 - t * 3.4);
                spot *= 1.0 - smoothstep(1.0,1.175,r);
                float fade = 1.0 - smoothstep(.23,1.0,t);

                // A cascade of individual cells burns out from near to far.
                float burn = t - (.31 - cell.x * .041 + seed * .19);
                float live = 1.0 - rupture * smoothstep(0.0,.085,burn);
                float crack = rupture * saturate(1.0 - abs(burn) * 8.0);
                float film = shell * (.022 + .13 * r*r*r + grid * (.08 + .25 * seed + .55 * crack));
                float light = inside * (film + .32 * wake + .42 * echo + grid * wake * .6 + .5 * crack);
                light += shell * (.66 * edge + .38 * halo * halo) + spot * spot * 1.7;
                float white = inside * (.53 * crest + .48 * crack * grid) + .21 * edge * shell + spot * spot;
                half3 tint = lerp(half3(.035,.61,1.0),half3(1.0,.13,.43),i.effect.r);
                half3 c = (tint * light + lerp(tint,half3(1,1,1),.7) * white) * fade * live;
                return half4(c,1);
            }
            ENDCG
        }
    }
}
