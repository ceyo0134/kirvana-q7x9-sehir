// Ceyo City ortak goruntu kodu: ton esleme ve sis. Ekstra ekran gecisi (post-process) olmadan,
// her yuzey kendi rengini dogrudan bitmis halde yazar: telefonda neredeyse bedava.
#ifndef CEYO_ORTAK
#define CEYO_ORTAK
sampler2D _CeyoGurultu;      // bulut/leke gurultusu (r: iri, g: orta, b: ince)
half _CeyoTon;               // 1: ton esleme burada, 0: ULTRA'da post-process yapar
half _CeyoPoz;               // pozlama
half _CeyoGece;              // 0 gunduz, 1 gece
half _CeyoIslak;             // 0 kuru, 1 yagmurda islak
half _CeyoGunduz;            // yaprak vb. icin ortam isigi carpani
float4 _CeyoGunYon;          // gunese (gece aya) dogru yon
half4 _CeyoGunRenk;          // gunes rengi x siddet (ufuk parlamasi)

inline half3 CeyoTon(half3 x)
{
    half3 y = max(x, 0) * _CeyoPoz;
    y = y * (1.0 + y * 0.09) / (1.0 + y * 0.62);         // parlak yerler patlamaz, golge ezilmez
    half l = dot(y, half3(0.2126, 0.7152, 0.0722));
    y = max(lerp(half3(l, l, l), y, 1.13), 0);           // hafif canlilik
    return lerp(x, y, _CeyoTon);
}

// x: sis miktari (0 yok, 1 tam)
inline half CeyoSisMiktari(float uzak)
{
    half f = 1.0 - saturate(uzak * unity_FogParams.z + unity_FogParams.w);
    return f * sqrt(f);
}

inline half3 CeyoSisRengi(float3 yon)
{
    half g = saturate(dot(yon, _CeyoGunYon.xyz));
    g *= g; g *= g;
    return unity_FogColor.rgb + _CeyoGunRenk.rgb * (g * g * 0.30 + g * 0.08);
}
#endif
