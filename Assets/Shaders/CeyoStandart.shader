// Unity "Standard" ile ayni ozellik adlari (oyun kodu degismeden calisir) + ton esleme, gunese dogru parlayan sis,
// araba vernigi, gece yanan pencereler, islak yolda su birikintisi, tekrar etmeyen cim, isik geciren yaprak.
Shader "Ceyo/Standart"
{
    Properties
    {
        _Color ("Renk", Color) = (1,1,1,1)
        _MainTex ("Doku", 2D) = "white" {}
        _Cutoff ("Kesim", Range(0,1)) = 0.5
        _Glossiness ("Puruzsuzluk", Range(0,1)) = 0.5
        _GlossMapScale ("Puruzsuzluk carpani", Range(0,1)) = 1
        [Gamma] _Metallic ("Metal", Range(0,1)) = 0
        _MetallicGlossMap ("Metal dokusu", 2D) = "white" {}
        _EmissionColor ("Isima", Color) = (0,0,0,1)
        _EmissionMap ("Isima dokusu", 2D) = "white" {}
        _Vernik ("Vernik", Range(0,1)) = 0
        [HideInInspector] _Mode ("_Mode", Float) = 0
        [HideInInspector] _SrcBlend ("_SrcBlend", Float) = 1
        [HideInInspector] _DstBlend ("_DstBlend", Float) = 0
        [HideInInspector] _ZWrite ("_ZWrite", Float) = 1
        [HideInInspector] _Cull ("_Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200
        Blend [_SrcBlend] [_DstBlend]
        ZWrite [_ZWrite]
        Cull [_Cull]

        CGPROGRAM
        #pragma surface surf Ceyo keepalpha finalcolor:son addshadow nofog nolightmap nodynlightmap nodirlightmap nometa exclude_path:deferred
        #pragma target 3.0
        #pragma multi_compile_local _ _ALPHATEST_ON _ALPHABLEND_ON _ALPHAPREMULTIPLY_ON
        #pragma multi_compile_local _ _EMISSION
        #pragma multi_compile_local _ _METALLICGLOSSMAP
        #pragma multi_compile_local _ _PENCERE _YOL _ZEMIN _YAPRAK _VERNIK
        #include "UnityPBSLighting.cginc"
        #include "CeyoOrtak.cginc"

        // Cim, kaya, yaprak mattir: ayna yansimasi ve parlama hesabi gorunmez ama piksel basina en pahali kisimdi.
        #if defined(_ZEMIN) || defined(_YAPRAK)
            #define CEYO_MAT 1
        #endif
        inline half4 LightingCeyo (SurfaceOutputStandard s, float3 viewDir, UnityGI gi)
        {
            #if defined(CEYO_MAT)
                half4 r;
                r.rgb = s.Albedo * (gi.light.color * saturate(dot(s.Normal, gi.light.dir)) + gi.indirect.diffuse);
                r.a = s.Alpha;
                return r;
            #else
                return LightingStandard(s, viewDir, gi);
            #endif
        }
        inline void LightingCeyo_GI (SurfaceOutputStandard s, UnityGIInput data, inout UnityGI gi)
        {
            #if defined(CEYO_MAT)
                gi = UnityGlobalIllumination(data, s.Occlusion, s.Normal);
            #else
                LightingStandard_GI(s, data, gi);
            #endif
        }

        sampler2D _MainTex, _MetallicGlossMap, _EmissionMap;
        half4 _Color;
        half4 _EmissionColor;
        half _Cutoff, _Glossiness, _GlossMapScale, _Metallic, _Vernik;

        struct Input
        {
            float2 uv_MainTex;
            float3 worldPos;
            float3 worldNormal;
        };

        float Rast(float3 p)
        {
            p = frac(p * float3(0.1031, 0.1030, 0.0973));
            p += dot(p, p.yxz + 33.33);
            return frac((p.x + p.y) * p.z);
        }

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            half4 c = tex2D(_MainTex, IN.uv_MainTex);
            half3 n = normalize(IN.worldNormal);
            float3 bak = normalize(_WorldSpaceCameraPos - IN.worldPos);
            half ndv = saturate(dot(n, bak));
            half met = _Metallic, sm = _Glossiness;
            half3 em = 0;

            #if defined(_ZEMIN)
                // ayni doku iki olcekte + iri leke: cim hali gibi tekrar etmez
                half3 c2 = tex2D(_MainTex, IN.uv_MainTex * 0.23 + 0.37).rgb;
                half iri = tex2D(_CeyoGurultu, IN.worldPos.xz * 0.0061).r;
                c.rgb = (c.rgb * 0.55 + c2 * 0.5) * (0.62 + iri * 0.8);
                c.rgb = lerp(c.rgb, c.rgb * half3(1.22, 1.06, 0.72), saturate(iri * 2.2 - 1.15) * 0.6);
            #endif
            c *= _Color;
            #if defined(_ALPHATEST_ON)
                clip(c.a - _Cutoff);
            #endif
            #if defined(_METALLICGLOSSMAP)
                half4 mg = tex2D(_MetallicGlossMap, IN.uv_MainTex);
                met = mg.r; sm = mg.a * _GlossMapScale;
            #endif
            #if defined(_EMISSION)
                em = tex2D(_EmissionMap, IN.uv_MainTex).rgb * _EmissionColor.rgb;
            #endif

            #if defined(_YOL)
                half leke = tex2D(_CeyoGurultu, IN.worldPos.xz * 0.013).r;
                c.rgb *= 0.86 + leke * 0.28;
                half duz = saturate(n.y * 4.0 - 3.0);
                half su = tex2D(_CeyoGurultu, IN.worldPos.xz * 0.031 + 0.21).g;
                su = smoothstep(0.70 - 0.2 * _CeyoIslak, 0.78 - 0.16 * _CeyoIslak, su) * _CeyoIslak * duz;
                c.rgb *= lerp(1.0, 0.45, su);
                sm = lerp(sm, 0.97, su);
                met = lerp(met, 0.32, su);
            #endif
            #if defined(_YAPRAK)
                c.rgb *= half3(0.80, 0.86, 0.74);
                em += c.rgb * 0.08 * _CeyoGunduz;
            #endif
            #if defined(_PENCERE)
                // gece pencereler: doku koyuysa cam say, oda oda rastgele yak
                if (_CeyoGece > 0.02)
                {
                    float yan = abs(n.x) > abs(n.z) ? IN.worldPos.z : IN.worldPos.x;
                    float derin = abs(n.x) > abs(n.z) ? IN.worldPos.x : IN.worldPos.z;
                    float2 g = float2(yan / 1.9, IN.worldPos.y / 3.1);
                    float3 oda = float3(floor(g), floor(derin / 9.0));
                    float r = Rast(oda + 11.0), r2 = Rast(oda.yzx + 37.0);
                    float2 k = frac(g);
                    half cer = smoothstep(0.10, 0.14, k.x) * smoothstep(0.90, 0.86, k.x) * smoothstep(0.20, 0.24, k.y) * smoothstep(0.88, 0.84, k.y);
                    half koyu = smoothstep(0.30, 0.05, dot(c.rgb, half3(0.33, 0.34, 0.33)));
                    half ac = step(0.80, r) * step(abs(n.y), 0.35) * cer * koyu * _CeyoGece;
                    half3 renk = r > 0.95 ? half3(0.50, 0.72, 1.0) : lerp(half3(1.0, 0.58, 0.22), half3(1.0, 0.82, 0.55), r2);
                    em += renk * ac * (0.30 + r2 * r2 * 1.1) * (0.55 + 0.6 * k.y);
                }
            #endif

            #if defined(UNITY_PASS_FORWARDBASE) && defined(_VERNIK)
                // araba vernigi: boyanin ustunde ikinci, cam gibi yansima katmani
                half v = _Vernik * smoothstep(0.5, 0.78, sm);
                half f = 1.0 - ndv; half f2 = f * f;
                half fr = 0.045 + 0.75 * f2 * f2 * f;
                half4 yan2 = UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0, reflect(-bak, n), 0.6);
                em += DecodeHDR(yan2, unity_SpecCube0_HDR) * (fr * v);
            #endif
            em += c.rgb * (1.0 - ndv) * 0.02 * _CeyoGunduz;

            o.Albedo = c.rgb;
            o.Metallic = met;
            o.Smoothness = sm;
            o.Emission = em;
            #if defined(_ALPHABLEND_ON) || defined(_ALPHAPREMULTIPLY_ON)
                o.Alpha = c.a;
            #else
                o.Alpha = 1;
            #endif
        }

        void son (Input IN, SurfaceOutputStandard o, inout fixed4 color)
        {
            float3 d = IN.worldPos - _WorldSpaceCameraPos;
            float uzak = length(d);
            half s = CeyoSisMiktari(uzak);
            half3 r = color.rgb;
            #if defined(UNITY_PASS_FORWARDADD)
                r *= 1.0 - s;
            #else
                half3 sis = CeyoSisRengi(d / max(uzak, 0.001));
                #if defined(_ALPHAPREMULTIPLY_ON)
                    sis *= color.a;
                #endif
                r = lerp(r, sis, s);
            #endif
            color.rgb = CeyoTon(r);
        }
        ENDCG
    }
    FallBack "VertexLit"
}
