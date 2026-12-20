// 02.12 Kuressaare puude lehe- ja oksakaardid: alfa-lõige, tipuvärv, kahepoolne ilma normaali pööramata (võra valgustub nagu pall). Tuult pole (tükivõrk).
Shader "Klotsi/KuresLeht"
{
    Properties
    {
        _BaseMap ("Lehed", 2D) = "white" {}
        _Cutoff ("Lõige", Range(0, 1)) = 0.42
    }
    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST; float4 _BaseMap_TexelSize; half _Cutoff;
        CBUFFER_END
        float4 _KHooaeg; // O-307 aastaajad (vt AtlasVC)
        float4 _KamA, _KamB; // O-311 kaamera (w=1 sees) ja Klotsu pea: võra kaamera ees / ümber hajub (täpiline lõige), kaamera ei lõika oksi
        void KamClip(float3 p, float4 cs)
        {
            if (_KamA.w < .5) return; float3 ab = _KamB.xyz - _KamA.xyz; float t = saturate(dot(p - _KamA.xyz, ab) / max(dot(ab, ab), 1e-4));
            float d = length(p - (_KamA.xyz + ab * t)), r = lerp(1.8, .7, t); float f = smoothstep(r, r * .55, d) * (1 - smoothstep(.8, .95, t));
            float n = frac(52.9829189 * frac(dot(floor(cs.xy), float2(0.06711056, 0.00583715)))); clip(n - f * 1.02);
        }
        half3 KLeht(half3 c, float3 p)
        {
            if (_KHooaeg.x > .001) { float hs = frac(sin(dot(floor(p.xz / 4.0), float2(12.9898, 78.233))) * 43758.5453); half3 sc = hs < .4 ? half3(.95, .55, .12) : hs < .75 ? half3(.95, .8, .22) : half3(.82, .27, .1); half l = dot(c, half3(.3, .59, .11)); c = lerp(c, l * sc * 2.3, _KHooaeg.x * .85); }
            if (_KHooaeg.y > .001) { half l = dot(c, half3(.3, .59, .11)); c = lerp(c, half3(.8, .86, .94) * (.5 + l * 1.3), _KHooaeg.y * .7); }
            return c;
        }
        // mip teeb alfa hõredaks → kaugemal tugevam, muidu kaob võra ja peenoksad muutuvad täppideks
        half Alfa(half a, float2 uv)
        {
            float2 q = uv * _BaseMap_TexelSize.zw; float2 dx = ddx(q), dy = ddy(q); float m = max(0, .5 * log2(max(dot(dx, dx), dot(dy, dy))));
            return a * (1 + m * (uv.x > .5 ? .1 : uv.y < .5 ? .04 : .22));
        }
        ENDHLSL
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; half3 normalWS : TEXCOORD2; half fog : TEXCOORD3; half4 color : COLOR; };
            Varyings vert(Attributes i)
            {
                Varyings o = (Varyings)0; o.positionWS = TransformObjectToWorld(i.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS); o.uv = i.uv; o.color = i.color; o.fog = ComputeFogFactor(o.positionCS.z); return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                half4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv); clip(Alfa(t.a, i.uv) - _Cutoff); KamClip(i.positionWS, i.positionCS);
                half3 n = normalize(i.normalWS); Light l = GetMainLight(TransformWorldToShadowCoord(i.positionWS)); half nl = dot(n, l.direction);
                half val = saturate(nl * .75 + .25); // pehme üleminek: leht laseb valgust läbi
                half3 tc = t.rgb * i.color.rgb; half sat = max(i.color.r, max(i.color.g, i.color.b)) - min(i.color.r, min(i.color.g, i.color.b)); if (sat > .06) { half3 lumine = KLeht(tc, i.positionWS); tc = lerp(tc, lumine, i.color.a < .9 ? .22 : 1); } // O-307 (hallid oksakaardid jäävad)
                half3 c = tc * (l.color * (val * (.25 + .75 * l.shadowAttenuation)) + SampleSH(n));
                return half4(MixFog(c, i.fog), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 w : TEXCOORD1; };
            Varyings vert(Attributes i) { Varyings o = (Varyings)0; float3 w = TransformObjectToWorld(i.positionOS.xyz); o.positionCS = TransformWorldToHClip(w); o.uv = i.uv; o.w = w; return o; }
            half4 frag(Varyings i) : SV_Target { clip(Alfa(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a, i.uv) - _Cutoff); KamClip(i.w, i.positionCS); return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 normalWS : TEXCOORD1; float3 w : TEXCOORD2; };
            Varyings vert(Attributes i) { Varyings o = (Varyings)0; float3 w = TransformObjectToWorld(i.positionOS.xyz); o.positionCS = TransformWorldToHClip(w); o.uv = i.uv; o.normalWS = TransformObjectToWorldNormal(i.normalOS); o.w = w; return o; }
            half4 frag(Varyings i) : SV_Target
            {
                clip(Alfa(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a, i.uv) - _Cutoff); KamClip(i.w, i.positionCS); float3 n = normalize(i.normalWS);
                #if defined(_GBUFFER_NORMALS_OCT)
                    float2 oct = PackNormalOctQuadEncode(n); float2 r = saturate(oct * .5 + .5); return half4(PackFloat2To888(r), 0);
                #else
                    return half4(n, 0);
                #endif
            }
            ENDHLSL
        }
    }
    FallBack Off
}
