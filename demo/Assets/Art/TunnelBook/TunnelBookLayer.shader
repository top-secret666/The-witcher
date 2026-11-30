Shader "Karkas/TunnelBookLayer"
{
    Properties
    {
        _MainTex ("Texture A (start blur)", 2D) = "white" {}
        _TexB ("Texture B (end blur)", 2D) = "white" {}
        _Blend ("Blend A to B", Range(0,1)) = 0
        _Tint ("Tint", Color) = (1,1,1,1)
    }

    // ---------- URP ----------
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Name "TunnelBookUnlit"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_TexB);    SAMPLER(sampler_TexB);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _TexB_ST;
                half4 _Tint;
                half _Blend;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings vert (Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                half4 a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                half4 b = SAMPLE_TEXTURE2D(_TexB, sampler_TexB, i.uv);
                half4 c = lerp(a, b, _Blend) * _Tint;
                return c;
            }
            ENDHLSL
        }
    }

    // ---------- fallback (built-in pipeline) ----------
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; sampler2D _TexB; fixed4 _Tint; half _Blend;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert (appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; return o; }
            fixed4 frag (v2f i) : SV_Target { return lerp(tex2D(_MainTex, i.uv), tex2D(_TexB, i.uv), _Blend) * _Tint; }
            ENDCG
        }
    }
}
