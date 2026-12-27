// An open pocket mirror for the UI. Something from the other side drifts over both of its glasses.
Shader "Grid Guys/Glass"
{
    Properties { [HideInInspector] _MainTex ("Unused, the UI asks for it", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _Palette[8];   // in the order of PaletteColor

            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy * 2 - 1;
                return o;
            }

            float Noise(float2 p)
            {
                float3 q = frac(p.xyx * 0.1031);
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            float Smooth(float2 p)
            {
                float2 c = floor(p), f = p - c;
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Noise(c), Noise(c + float2(1, 0)), f.x), lerp(Noise(c + float2(0, 1)), Noise(c + 1), f.x), f.y);
            }

            // Below 0 inside, in about the units of p.
            float Oval(float2 p, float2 centre, float2 size, float2 turn)
            {
                p -= centre;
                p = float2(dot(p, turn), dot(p, float2(-turn.y, turn.x)));
                float k = length(p / size), g = length(p / (size * size));
                return k * (k - 1) / max(g, 0.001);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 p = i.uv;
                float lid = Oval(p, float2(0.36, 0.34), float2(0.56, 0.38), normalize(float2(0.5, 1)));
                float cup = Oval(p, float2(-0.24, -0.5), float2(0.62, 0.24), normalize(float2(1, 0.06)));
                float hinge = length(p - float2(0.24, -0.3)) - 0.1;
                float edge = fwidth(p.x), glass = min(lid, cup), rim = 0.085;

                // Colours of the level, more or less grainy, on their way past.
                float2 at = p * 1.7 + (cup < lid ? float2(5, 3) : 0);
                float t = _Time.y * 0.35, grain = Noise(floor(i.pos.xy / max(1, round(_ScreenParams.x / 540))));
                float4 c = _Palette[0];
                if (grain < smoothstep(0.42, 0.85, Smooth(at + float2(t, -0.6 * t)))) c = _Palette[1];
                if (grain < smoothstep(0.5, 0.85, Smooth(at * float2(0.8, 1.5) + float2(-0.8 * t, 0.7 * t) + 9))) c = _Palette[6];
                if (grain < smoothstep(0.55, 1, Smooth(at * float2(0.7, 1.9) + float2(0.5 * t, t) + 21))) c = _Palette[4];

                c = lerp(c, _Palette[4], saturate((glass + rim) / edge + 0.5));
                c.a = saturate(0.5 - min(glass, hinge) / edge);
                return c;
            }
            ENDCG
        }
    }
}
