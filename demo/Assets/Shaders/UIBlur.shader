Shader "Karkas/UIBlur"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        _BlurSize ("Blur Size", Range(0, 32)) = 0
        _FogColor ("Fog Color", Color) = (0.0157, 0.0118, 0.0078, 1)
        _FogAmount ("Fog Amount", Range(0, 1)) = 0
        _NoiseStrength ("Noise Strength", Range(0, 1)) = 0

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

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
            Name "Default"
        CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float4 _MainTex_TexelSize;
            fixed4 _Color;
            fixed4 _TextureSampleAdd;
            float4 _ClipRect;
            float _BlurSize;
            fixed4 _FogColor;
            float _FogAmount;
            float _NoiseStrength;

            v2f vert(appdata_t v)
            {
                v2f OUT;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                OUT.worldPosition = v.vertex;
                OUT.vertex = UnityObjectToClipPos(v.vertex);
                OUT.texcoord = TRANSFORM_TEX(v.texcoord, _MainTex);
                OUT.color = v.color * _Color;
                return OUT;
            }

            float Hash21(float2 p)
            {
                float3 p3 = frac(float3(p.xyx) * 0.1031);
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
            }

            // Широкий 9-tap: имитирует downscale×upsample из WakeVisionRenderer.
            fixed4 SampleBlur(float2 uv)
            {
                if (_BlurSize < 0.05)
                    return tex2D(_MainTex, uv);

                float2 t = _MainTex_TexelSize.xy * _BlurSize;
                fixed4 c = tex2D(_MainTex, uv) * 0.25;
                c += tex2D(_MainTex, uv + float2( t.x,  0)) * 0.125;
                c += tex2D(_MainTex, uv + float2(-t.x,  0)) * 0.125;
                c += tex2D(_MainTex, uv + float2( 0,  t.y)) * 0.125;
                c += tex2D(_MainTex, uv + float2( 0, -t.y)) * 0.125;
                c += tex2D(_MainTex, uv + float2( t.x,  t.y)) * 0.0625;
                c += tex2D(_MainTex, uv + float2(-t.x,  t.y)) * 0.0625;
                c += tex2D(_MainTex, uv + float2( t.x, -t.y)) * 0.0625;
                c += tex2D(_MainTex, uv + float2(-t.x, -t.y)) * 0.0625;
                return c;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                half4 color = (SampleBlur(IN.texcoord) + _TextureSampleAdd) * IN.color;
                color.rgb = lerp(color.rgb, _FogColor.rgb, saturate(_FogAmount));

                if (_NoiseStrength > 0.001)
                {
                    float frame = floor(_Time.y * 60.0);
                    float2 pix = floor(IN.texcoord * _MainTex_TexelSize.zw);
                    float n = Hash21(pix + frame * 17.0);
                    if (n < 0.0025)
                    {
                        float tone = 90.0 / 255.0 + Hash21(pix + 3.14) * (80.0 / 255.0);
                        float a = (28.0 + Hash21(pix + 9.9) * 40.0) / 255.0;
                        a *= _NoiseStrength * 0.55;
                        color.rgb = lerp(color.rgb, tone.xxx, saturate(a));
                    }
                }

                #ifdef UNITY_UI_CLIP_RECT
                color.a *= UnityGet2DClipping(IN.worldPosition.xy, _ClipRect);
                #endif

                #ifdef UNITY_UI_ALPHACLIP
                clip(color.a - 0.001);
                #endif

                return color;
            }
        ENDCG
        }
    }

    Fallback "UI/Default"
}
