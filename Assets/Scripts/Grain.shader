// Two flat colours mixed by per-pixel noise, like a grainy print.
Shader "Grid Guys/Grain"
{
    Properties
    {
        [Enum(PaletteColor)] _Light ("Light", Float) = 5
        [Enum(PaletteColor)] _Dark ("Dark", Float) = 4
        _Speck ("Grain everywhere", Range(0,1)) = 0.05
        _Depth ("Grain from the mesh (top to bottom)", Range(0,1)) = 0
        _Side ("Grain on faces turned from the light", Range(0,1)) = 0
        [Toggle] _Clip ("Cut at the board frame", Float) = 0
        [Enum(UnityEngine.Rendering.CompareFunction)] _StencilComp ("Hole test", Float) = 8
        [Enum(UnityEngine.Rendering.StencilOp)] _StencilPass ("Hole write", Float) = 0
        _ColorMask ("Color mask", Float) = 15
        [Toggle] _ZWrite ("Z write", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            // Stencil 1 marks hole mouths: the floor skips them, the pits only show there.
            Stencil { Ref 1 Comp [_StencilComp] Pass [_StencilPass] }
            ColorMask [_ColorMask]
            ZWrite [_ZWrite]

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            float4 _Palette[8];   // the level's colours, in the order of PaletteColor
            float _Light, _Dark;
            half _Speck, _Depth, _Side, _Clip;
            float4 _BoardFrame;   // half width, half height, seen from the camera

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 shade : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 view : TEXCOORD0;   // xy seen from the camera, z = depth under the floor
                half dark : TEXCOORD1;
                nointerpolation fixed4 lightColor : COLOR0;
                nointerpolation fixed4 darkColor : COLOR1;
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.view = float3(UnityObjectToViewPos(v.vertex).xy, mul(unity_ObjectToWorld, v.vertex).z);
                half lit = dot(UnityObjectToWorldNormal(v.normal), normalize(float3(0.1, -0.5, -0.85)));
                o.dark = _Speck + _Depth * v.shade.x + _Side * saturate(1 - lit);
                o.lightColor = _Palette[(int)_Light];
                o.darkColor = _Palette[(int)_Dark];
                return o;
            }

            float Noise(float2 p)
            {
                float3 q = frac(p.xyx * 0.1031);
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                // Outside the frame there is no floor to hide a sinking shape.
                if (_Clip > 0.5 || i.view.z > 0.001) clip(_BoardFrame.xy - abs(i.view.xy));
                // About 540 grains across the screen, whatever its resolution.
                float grain = max(1, round(_ScreenParams.x / 540));
                return Noise(floor(i.pos.xy / grain)) < i.dark ? i.darkColor : i.lightColor;
            }
            ENDCG
        }
    }
}
