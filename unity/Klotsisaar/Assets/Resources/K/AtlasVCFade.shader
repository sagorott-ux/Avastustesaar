// 26.11 läbipaistva servaga variant (teed, rajad, plats sulavad murusse). Algne: AtlasVC. // O-266 samm 1: klotsiatlas + tipuvärv (Lohesaare maapind: sujuv muru ilma 2 m ruutudeta, tumedam maa majade ja puude ümber).
// Valgus täpselt nagu URP Lit (UniversalFragmentPBR, sile 0,08): põhivalgus + varjud (ka pehmed), SH, SSAO, udu. Varju/sügavuse käigud URP Lit-ist.
Shader "Klotsi/AtlasVCFade"
{
    Properties
    {
        _BaseMap ("Atlas", 2D) = "white" {}
        _BaseColor ("Color", Color) = (1, 1, 1, 1)
        _Smoothness ("Smoothness", Range(0, 1)) = 0.08
        _Ground ("Maapind (Gemini tekstuurid)", 2DArray) = "" {}
        _HasGround ("Maapind olemas", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-50" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D_ARRAY(_Ground); SAMPLER(sampler_Ground); half4 _MuruTint; half4 _MargLiiv;
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _Smoothness;
                half _HasGround;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; float2 uv2 : TEXCOORD1; float2 lay : TEXCOORD2; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; half3 normalWS : TEXCOORD2; half fog : TEXCOORD3; float4 shadowCoord : TEXCOORD4; float2 uv2 : TEXCOORD5; float2 lay : TEXCOORD6; half4 color : COLOR; };

            Varyings vert(Attributes i)
            {
                Varyings o = (Varyings)0;
                VertexPositionInputs p = GetVertexPositionInputs(i.positionOS.xyz);
                o.positionCS = p.positionCS; o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.uv = i.uv; o.uv2 = i.uv2; o.lay = i.lay; o.color = i.color; o.fog = ComputeFogFactor(p.positionCS.z);
                o.shadowCoord = GetShadowCoord(p);
                return o;
            }

            // 26.11 Gemini maapinnatekstuurid (Ott: „tee tekstuurid Geminiga“): maailma xz järgi, kiht = lay (−1 = atlas); muru kahe mõõtkavaga (kordus ei paista)
            half3 Maa(float k, float3 p)
            {
                float t = k < .5 ? 6.0 : k < 1.5 ? 6.0 : k < 2.5 ? 3.2 : k < 4.5 ? 7.0 : k < 5.5 ? 4.5 : k < 6.5 ? 9.0 : k < 8.5 ? 3.0 : k < 9.5 ? 5.0 : k < 10.5 ? 4.0 : k < 11.5 ? 2.0 : 3.0; float2 w = p.xz / t;
                half3 c = SAMPLE_TEXTURE2D_ARRAY(_Ground, sampler_Ground, w, k).rgb;
                if (k < 1.5) c = lerp(c, SAMPLE_TEXTURE2D_ARRAY(_Ground, sampler_Ground, float2(w.y, -w.x) * .31 + float2(.37, .11), k).rgb, .45);
                else if (k > 2.5 && k < 3.5) { half z = saturate(sin(p.x * .045 + 1.3) * sin(p.z * .061 + .7) * 2.2 - .35); if (z > .01) c = lerp(c, SAMPLE_TEXTURE2D_ARRAY(_Ground, sampler_Ground, p.xz / 3.5, 8).rgb, z); } // rannas kiviklibu laigud
                if (k < 1.5 || (k > 6.5 && k < 7.5)) { half l = dot(c, half3(.3, .59, .11)); c = lerp(c, l * half3(.5, 1.2, .32) * 1.15, _MuruTint.a * .8); } // 27.11 muru rohelisemaks: heledus samaks, toon roheliseks (korrutamine jättis kollaseks)
                return c;
            }
            half4 frag(Varyings i) : SV_Target
            {
                InputData d = (InputData)0;
                d.positionWS = i.positionWS; d.positionCS = i.positionCS;
                d.normalWS = normalize(i.normalWS);
                d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    d.shadowCoord = i.shadowCoord;
                #else
                    d.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                #endif
                d.fogCoord = i.fog;
                d.bakedGI = SampleSH(d.normalWS);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                d.shadowMask = half4(1, 1, 1, 1);

                SurfaceData s = (SurfaceData)0;
                // 26.11 sujuv üleminek: teine atlase lahter (uv2), kaal = 1 - tipuvärvi alfa (tavaline võrk: alfa 1 → ainult uv)
                half w = 0; bool g = _HasGround > .5; // 26.11 hajuv serv: tipu alfa = läbipaistvus
                half3 t1 = (g && i.lay.x > -.5) ? Maa(round(i.lay.x), i.positionWS) : SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                if (w > 0.002) t1 = lerp(t1, (g && i.lay.y > -.5) ? Maa(round(i.lay.y), i.positionWS) : SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv2).rgb, w);
                if (_MargLiiv.a > .5 && g && i.lay.x > -.5) { half wl = 1 - smoothstep(_MargLiiv.x, _MargLiiv.y, i.positionWS.y); t1 *= lerp(half3(1, 1, 1), half3(.66, .62, .6), wl); } // 27.11 märg liiv veepiiril
                s.albedo = t1 * _BaseColor.rgb * i.color.rgb;
                s.alpha = 1; s.metallic = 0; s.specular = half3(0, 0, 0); s.smoothness = _Smoothness; s.occlusion = 1;
                s.normalTS = half3(0, 0, 1);

                half4 c = UniversalFragmentPBR(d, s);
                c.rgb = MixFog(c.rgb, i.fog);
                c.a = saturate(i.color.a);
                return c;
            }
            ENDHLSL
        }

    }
    FallBack "Universal Render Pipeline/Lit"
}
