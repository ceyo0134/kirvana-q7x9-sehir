// Gokyuzu: ufuk sisle birebir ayni renkte biter, gercek bulut, gun batimi, gece yildiz ve ay. Piksel basina 3 doku okur.
Shader "Ceyo/Gokyuzu"
{
    Properties
    {
        _Exposure ("Pozlama", Float) = 1
        _Ust ("Tepe rengi", Color) = (0.16,0.36,0.72,1)
        _Bulut ("Bulut", Range(0,1)) = 0.45
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "CeyoOrtak.cginc"
            half _Exposure, _Bulut;
            half4 _Ust;
            struct v2f { float4 pos : SV_POSITION; float3 d : TEXCOORD0; };
            v2f vert (float4 v : POSITION)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v);
                o.d = v.xyz;
                return o;
            }
            float Rast2(float2 p) { p = frac(p * float2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x * 7.13); }
            half4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.d);
                float y = max(d.y, 0.0);
                half3 ufuk = CeyoSisRengi(d);
                half3 c = lerp(ufuk, _Ust.rgb, 1.0 - exp(-y * 4.6));
                half sd = saturate(dot(d, _CeyoGunYon.xyz));
                half gun = 1.0 - _CeyoGece;
                c += _CeyoGunRenk.rgb * (pow(sd, 40.0) * 0.35 + pow(sd, 7.0) * 0.10) * gun;
                if (_CeyoGece > 0.02)
                {
                    // yildizlar
                    float2 q = float2(atan2(d.x, d.z) * 130.0, d.y * 165.0), h = floor(q);
                    float r = Rast2(h + 3.0);
                    float2 k = frac(q) - 0.5;
                    c += half3(0.75, 0.85, 1.0) * step(0.985, r) * saturate(1.0 - dot(k, k) * 9.0) * smoothstep(0.08, 0.35, d.y) * (r * 60.0 - 58.9) * _CeyoGece;
                }
                // gunes / ay diski
                c += _CeyoGunRenk.rgb * smoothstep(0.99925, 0.99965, sd) * 9.0 * gun;
                c += half3(0.95, 0.97, 1.0) * smoothstep(0.99905, 0.99930, sd) * 1.1 * _CeyoGece;
                {
                    float2 p = d.xz / (y + 0.17) * 0.115 + _Time.x * float2(0.010, 0.006);
                    half n = tex2D(_CeyoGurultu, p).r * 0.68 + tex2D(_CeyoGurultu, p * 3.1 + 0.3).g * 0.32;
                    half g = tex2D(_CeyoGurultu, p + _CeyoGunYon.xz * 0.018).r;
                    half ort = smoothstep(0.80 - _Bulut * 0.55, 1.02 - _Bulut * 0.42, n);
                    half isik = saturate(0.66 + (n - g) * 2.6);
                    half3 b = lerp(ufuk * 0.62 + _Ust.rgb * 0.22, ufuk * 0.55 + _CeyoGunRenk.rgb * 0.62 + 0.10 * gun, isik);
                    b += _CeyoGunRenk.rgb * pow(sd, 9.0) * 0.35 * gun;
                    c = lerp(c, b, ort * smoothstep(0.004, 0.16, d.y) * 0.94);
                }
                c = lerp(c, ufuk * 0.92, smoothstep(0.0, -0.05, d.y));
                return half4(CeyoTon(c * _Exposure), 1);
            }
            ENDCG
        }
    }
}
