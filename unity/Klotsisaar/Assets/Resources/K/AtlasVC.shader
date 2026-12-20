// O-266 samm 1: klotsiatlas + tipuvärv (Lohesaare maapind: sujuv muru ilma 2 m ruutudeta, tumedam maa majade ja puude ümber).
// Valgus täpselt nagu URP Lit (UniversalFragmentPBR, sile 0,08): põhivalgus + varjud (ka pehmed), SH, SSAO, udu. Varju/sügavuse käigud URP Lit-ist.
Shader "Klotsi/AtlasVC"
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
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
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
            TEXTURE2D_ARRAY(_Ground); SAMPLER(sampler_Ground); half4 _MuruTint; half4 _MargLiiv; half _KuresServ; half _KVana;
            // O-319 (Ott 11.12: „näeb välja nagu paberist makett“): protseduuriline ilmastik – väärtusmüra maailma koordinaatides
            float KH(float2 q) { return frac(sin(dot(q, float2(127.1, 311.7))) * 43758.5453); }
            float KN(float2 q) { float2 i = floor(q), f = frac(q); f = f * f * (3 - 2 * f); return lerp(lerp(KH(i), KH(i + float2(1, 0)), f.x), lerp(KH(i + float2(0, 1)), KH(i + 1), f.x), f.y); }
            half3 Vana(half3 c, float3 p, half3 n, bool maa, float kk)
            {
                if (maa) { if (kk > 8.5 && kk < 9.5) { half v = KN(p.xz * .09) * .6 + KN(p.xz * .37) * .4; c *= .84 + .32 * v; half lp = smoothstep(.72, .78, KN(p.xz * .05 + 17.3)); c = lerp(c, c * .78, lp); } return c; } // asfalt: heledamad/tumedamad laigud + paigaldatud lapid
                half ay = abs(n.y);
                if (ay < .3) { float u = p.x * n.z - p.z * n.x; half big = KN(float2(u * .18, p.y * .25)); half tr = KN(float2(u * 2.3, p.y * .12)); half yl = frac(p.y / 3.1); // sein: suured toonilaigud, vihmatriibud korruse ülaservast alla
                  half md = KN(float2(u * .9, p.y * .9)); c *= (.86 + .22 * big) * (.95 + .1 * md); c *= 1 - .17 * smoothstep(.5, .95, tr) * (1 - yl); return c; }
                if (ay < .97) { half m = KN(p.xz * .21) * .65 + KN(p.xz * 1.3) * .35; c *= .8 + .3 * m; c = lerp(c, c * half3(.8, .9, .7), smoothstep(.58, .9, KN(p.xz * .11 + 5.1)) * .7); } // katus: tumenemine ja samblalaigud
                return c;
            }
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

// O-307 aastaajad: x sügis (lehed kollaseks-oranžiks), y talv (lumi ülespoole pindadel, härmas lehed), z kevad
            float4 _KHooaeg; float4 _KLehtUV;
            half3 KLeht(half3 c, float3 p)
            {
                if (_KHooaeg.x > .001) { float hs = frac(sin(dot(floor(p.xz / 4.0), float2(12.9898, 78.233))) * 43758.5453); half3 sc = hs < .4 ? half3(.95, .55, .12) : hs < .75 ? half3(.95, .8, .22) : half3(.82, .27, .1); half l = dot(c, half3(.3, .59, .11)); c = lerp(c, l * sc * 2.3, _KHooaeg.x * .85); }
                if (_KHooaeg.y > .001) { half l = dot(c, half3(.3, .59, .11)); c = lerp(c, half3(.8, .86, .94) * (.5 + l * 1.3), _KHooaeg.y * .7); }
                return c;
            }
            // 26.11 Gemini maapinnatekstuurid (Ott: „tee tekstuurid Geminiga“): maailma xz järgi, kiht = lay (−1 = atlas); muru kahe mõõtkavaga (kordus ei paista)
            half3 Maa(float k, float3 p)
            {
                float t = k < .5 ? 6.0 : k < 1.5 ? 6.0 : k < 2.5 ? 3.2 : k < 4.5 ? 7.0 : k < 5.5 ? 4.5 : k < 6.5 ? 9.0 : k < 8.5 ? 3.0 : k < 9.5 ? 5.0 : k < 10.5 ? 4.0 : k < 11.5 ? 2.0 : 3.0; float2 w = p.xz / t; // 30.11 9 asfalt, 10 betoonplaat, 11 graniit, 12 kruus
                half3 c = SAMPLE_TEXTURE2D_ARRAY(_Ground, sampler_Ground, w, k).rgb;
                if (k > 8.5 && k < 9.5) c = c * 1.4 + .012; // 02.12 asfalt oli liiga must (ortofoto: keskmine hall)
                if (k < 1.5) c = lerp(c, SAMPLE_TEXTURE2D_ARRAY(_Ground, sampler_Ground, float2(w.y, -w.x) * .31 + float2(.37, .11), k).rgb, .45);
                else if (k > 2.5 && k < 3.5) { half z = saturate(sin(p.x * .045 + 1.3) * sin(p.z * .061 + .7) * 2.2 - .35); if (z > .01 && _KuresServ < .5) c = lerp(c, SAMPLE_TEXTURE2D_ARRAY(_Ground, sampler_Ground, p.xz / 3.5, 8).rgb, z); } // rannas kiviklibu laigud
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
                half w = saturate(1 - i.color.a); if (_KuresServ > .5) w = smoothstep(.24, .76, w); bool g = _HasGround > .5; // 02.12 Kuressaare: kihtide piir teravam (kaal on pidev)
                half3 t1 = (g && i.lay.x > -.5) ? Maa(round(i.lay.x), i.positionWS) : SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                if (w > 0.002) t1 = lerp(t1, (g && i.lay.y > -.5) ? Maa(round(i.lay.y), i.positionWS) : SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv2).rgb, w);
                if (_MargLiiv.a > .5 && g && i.lay.x > -.5) { half wl = 1 - smoothstep(_MargLiiv.x, _MargLiiv.y, i.positionWS.y); t1 *= lerp(half3(1, 1, 1), half3(.66, .62, .6), wl); } // 27.11 märg liiv veepiiril
                s.albedo = t1 * _BaseColor.rgb * i.color.rgb;
                if (_KVana > .5 && _KuresServ > .5) s.albedo = Vana(s.albedo, i.positionWS, d.normalWS, g && i.lay.x > -.5, round(i.lay.x));
                if (_KHooaeg.x + _KHooaeg.y > .001)
                {   // O-307: lehestik (LehtKevad lahter) sügis/härm; muu: lumi ülespoole pindadel, sügisel kollakam muru
                    bool maa = g && i.lay.x > -.5; float kk = round(i.lay.x);
                    if (!maa && i.uv.x >= _KLehtUV.x && i.uv.x <= _KLehtUV.z && i.uv.y >= _KLehtUV.y && i.uv.y <= _KLehtUV.w) s.albedo = KLeht(s.albedo, i.positionWS);
                    else
                    {
                        if (_KHooaeg.x > .001 && maa && kk < 1.5) { half l = dot(s.albedo, half3(.3, .59, .11)); s.albedo = lerp(s.albedo, l * half3(1.25, 1.05, .45), _KHooaeg.x * .5); }
                        if (_KHooaeg.y > .001)
                        {
                            float3 p = i.positionWS; half nz = .5 + .25 * sin(p.x * .7 + sin(p.z * .5) * 2) + .25 * sin(p.z * .9 + p.x * .3);
                            half sm = smoothstep(.45, .8, d.normalWS.y) * _KHooaeg.y; if (maa && kk > 8.5 && kk < 11.5) sm *= .25 + .35 * nz; else sm *= .78 + .22 * nz; // tänavad lükatud
                            s.albedo = lerp(s.albedo, half3(.86, .89, .94), sm);
                        }
                    }
                }
                s.alpha = 1; s.metallic = 0; s.specular = half3(0, 0, 0); s.smoothness = _Smoothness; s.occlusion = 1;
                s.normalTS = half3(0, 0, 1);

                half4 c = UniversalFragmentPBR(d, s);
                if (_KuresServ > .5) { half hm = max(c.r, max(c.g, c.b)); if (hm > .55) c.rgb *= (.55 + (hm - .55) / (1 + (hm - .55) * 3.2)) / hm; } // 02.12 päikeses valge sein: pehme põlv, krohvi muster jääb alles
                c.rgb = MixFog(c.rgb, i.fog);
                c.a = 1;
                return c;
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
    FallBack "Universal Render Pipeline/Lit"
}
