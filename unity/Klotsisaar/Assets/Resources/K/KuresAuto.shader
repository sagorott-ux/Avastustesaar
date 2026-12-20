// 02.12 Kuressaare autod: läikiv värv, klaas ja velg. Tipuvärv = toon (lineaarne), uv.x = läige 0..1. Peegeldus = arvutatud taevas + tume majade joon (ilma kuupkaardita).
Shader "Klotsi/KuresAuto"
{
    Properties
    {
        _BaseMap ("Valge", 2D) = "white" {}
        _BaseColor ("Toon", Color) = (1,1,1,1)
        _Cutoff ("Lõige", Range(0, 1)) = 0.5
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
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD1; half3 normalWS : TEXCOORD2; half2 lf : TEXCOORD3; half3 color : COLOR; };
            Varyings vert(Attributes i)
            {
                Varyings o = (Varyings)0; o.positionWS = TransformObjectToWorld(i.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS); o.color = i.color.rgb; o.lf = half2(i.uv.x, ComputeFogFactor(o.positionCS.z)); return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normalWS), v = normalize(GetWorldSpaceViewDir(i.positionWS)); half g = i.lf.x;
                Light l = GetMainLight(TransformWorldToShadowCoord(i.positionWS)); half nl = saturate(dot(n, l.direction)) * l.shadowAttenuation;
                half3 c = i.color * (l.color * nl + SampleSH(n));
                half3 r = reflect(-v, n); half hz = .10 + .05 * sin(r.x * 7 + r.z * 3) + .04 * sin(r.z * 13 - r.x * 5); // majade ja puude siluett peegelduses
                half3 sky = lerp(half3(.58, .68, .76), half3(.15, .30, .58), saturate(r.y * 1.5)), maa = lerp(half3(.10, .10, .095), half3(.07, .08, .065), saturate(r.y * 8));
                half3 env = lerp(maa, sky, smoothstep(hz - .04, hz + .04, r.y));
                half f = (.04 + .05 * g + .91 * pow(1 - saturate(dot(n, v)), 5)) * g;
                half nh = saturate(dot(n, normalize(l.direction + v))); half sp = (pow(nh, 300) * 5 + pow(nh, 40) * .22) * g * nl;
                c = c * (1 - f) + env * f * 1.25 + l.color * sp;
                return half4(MixFog(c, i.lf.y), 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
    FallBack "Universal Render Pipeline/Lit"
}
