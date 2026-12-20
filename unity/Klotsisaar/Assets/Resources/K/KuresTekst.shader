// 02.12 poesildi tekst: fondi oma varjutis joonistas läbi majade (ZTest Always) → siin sügavuskontrolliga
Shader "Klotsi/KuresTekst"
{
    Properties { _MainTex ("Font", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; half4 c : COLOR; };
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; half fog : TEXCOORD1; half4 c : COLOR; };
            V vert(A i) { V o = (V)0; o.p = TransformObjectToHClip(i.p.xyz); o.uv = i.uv; o.c = i.c; o.fog = ComputeFogFactor(o.p.z); return o; }
            half4 frag(V i) : SV_Target { half a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a * i.c.a; clip(a - .02); return half4(MixFog(i.c.rgb * .85, i.fog), a); }
            ENDHLSL
        }
    }
    FallBack Off
}
