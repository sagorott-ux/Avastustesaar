// 27.11 (Ott: Oceanhorn 2 suund, variant B): stiliseeritud meri telefonile.
// Sügavus tuleb sügavuskaardist (_DepthMap, arvutatud saare ehitamisel C#-is), mitte kaamera sügavustekstuurist: odav ja töötab igal telefonil.
// Madal vesi läbipaistev türkiis, sügav vesi sinine, kaldal liikuvad vahujooned, päikesehelk lainetel.
Shader "Klotsi/Vesi"
{
    Properties
    {
        _DepthMap ("Sügavus (R = m / 10)", 2D) = "black" {}
        _MapRect ("Kaardi ala (x0, z0, laius, veetase)", Vector) = (-256, -256, 512, 0)
        _Shallow ("Madal", Color) = (0.3, 0.9, 0.85, 1)
        _Deep ("Sügav", Color) = (0.05, 0.36, 0.62, 1)
        _Far ("Kauge", Color) = (0.1, 0.5, 0.78, 1)
        _Foam ("Vaht", Color) = (1, 1, 1, 1)
        _BaseMap ("Maalitud muster", 2D) = "white" {}
        _Lines ("Kaldale veerevad jooned", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }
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
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_DepthMap); SAMPLER(sampler_DepthMap);
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _MapRect; half4 _Shallow; half4 _Deep; half4 _Far; half4 _Foam; float4 _BaseMap_ST; half _Lines;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half fog : TEXCOORD1; };

            Varyings vert(Attributes i)
            {
                Varyings o = (Varyings)0; VertexPositionInputs p = GetVertexPositionInputs(i.positionOS.xyz);
                o.positionCS = p.positionCS; o.positionWS = p.positionWS; o.fog = ComputeFogFactor(p.positionCS.z); return o;
            }
            float4 _KHooaeg;   // y = talv (vt KuresHooaeg)
            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float Noise(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y); }

            half4 frag(Varyings i) : SV_Target
            {
                float3 p = i.positionWS; float t = _Time.y;
                float2 muv = (p.xz - _MapRect.xy) / _MapRect.z; bool inMap = all(muv > 0) && all(muv < 1);
                float d = inMap ? SAMPLE_TEXTURE2D(_DepthMap, sampler_DepthMap, muv).r * 20 - 10 + _MapRect.w : 10; // meetrit (w = veetase)
                // lainete normaal kahest liikuvast mürast (päikesehelk)
                float2 q = p.xz * .18; float n1 = Noise(q + float2(t * .35, t * .2)), n2 = Noise(q * 1.9 - float2(t * .25, -t * .3));
                float3 nrm = normalize(float3((n1 - .5) * .5 + (n2 - .5) * .35, 1, (n2 - .5) * .5 - (n1 - .5) * .3));
                // värv sügavuse järgi
                half k = saturate(d / 4.5); half3 col = lerp(_Shallow.rgb, _Deep.rgb, k * k * (3 - 2 * k));
                half talv = _KHooaeg.y; half3 kauge = lerp(_Far.rgb, half3(.22, .34, .45), talv); col = lerp(col, lerp(half3(.2, .32, .4), half3(.07, .16, .27), k), talv);   // talvine vesi
                float dist = distance(p, _WorldSpaceCameraPos); col = lerp(col, kauge, saturate((dist - 60) / 200) * .6);
                half3 pm = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, p.xz * _BaseMap_ST.xy * .05 + float2(t * .006, t * .004)).rgb; col *= lerp(1, pm * 1.25, .25); // Otti maalitud meri õrnalt peal
                // vaht: kaldajoon + kaldale veerevad jooned (madalas)
                float edge = Noise(p.xz * .6 + t * .2);
                half foam = 1 - smoothstep(.15, .55 + edge * .25, d);
                float wave = frac(d * .9 - t * .22 + Noise(p.xz * .08) * .6); half lines = smoothstep(.9, .96, wave) * (1 - smoothstep(.6, 2.4, d)) * step(.38, Noise(p.xz * .35 + t * .05));
                foam = saturate(max(foam, lines * .85 * _Lines));
                // stiliseeritud valged lainehelgid kogu merel (Oceanhorni-laadne joonistatud vesi)
                float2 cq = p.xz * float2(.11, .16) + float2(t * .05, -t * .03); float cr = Noise(cq) * .6 + Noise(cq * 2.7 + 3.1) * .4;
                half crest = smoothstep(.635, .65, cr) * (1 - smoothstep(.655, .67, cr)) * saturate(d / 1.5) * (1 - saturate((distance(p, _WorldSpaceCameraPos) - 25) / 120));
                // valgus
                Light L = GetMainLight(TransformWorldToShadowCoord(p)); float3 v = normalize(_WorldSpaceCameraPos - p);
                half ndl = saturate(dot(nrm, L.direction)) * .35 + .65; half sh = lerp(.7, 1, L.shadowAttenuation);
                float3 h = normalize(L.direction + v); half spec = pow(saturate(dot(nrm, h)), 180) * 2.2 * sh;
                half fres = pow(1 - saturate(dot(v, float3(0, 1, 0))), 4);
                half3 sky = SampleSH(float3(0, 1, 0));
                half3 c = col * L.color * ndl * sh + col * sky * .25;
                c = lerp(c, lerp(kauge, sky, .35) * 1.05, fres * .3) + spec * L.color * (1 - talv * .5); // madalas vaates sinine, mitte hall taevapeegel
                c = lerp(c, _Foam.rgb * (L.color * .85 + sky * .3), saturate(foam + crest * .55 * _Lines));
                half a = lerp(lerp(.35, 1, saturate(d / 3)), 1, foam); // sügavas läbipaistmatu (põhja astmed paistsid ülalt läbi)
                if (talv > .001)
                {   // jää: madal kaldavesi ja linnuse vallikraav, lumelaigud ja praod
                    float nn = Noise(p.xz * .05) * 2.4 + Noise(p.xz * .19) * .8;
                    half ice = max(1 - smoothstep(2.3, 2.5, d + nn - 1.6), 1 - smoothstep(250, 264, distance(p.xz, float2(-357, -651)) + nn * 6)) * talv;
                    half3 ic = lerp(half3(.6, .7, .8), half3(.88, .91, .95), smoothstep(.44, .64, Noise(p.xz * .11 + 7) * .7 + Noise(p.xz * .5) * .3));
                    ic *= 1 - .18 * (1 - smoothstep(.004, .022, abs(Noise(p.xz * .23 + 3) - .5)));
                    c = lerp(c, ic * (L.color * saturate(L.direction.y) * L.shadowAttenuation + sky), ice); a = lerp(a, 1, ice);
                }
                c = MixFog(c, i.fog);
                return half4(c, a);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
