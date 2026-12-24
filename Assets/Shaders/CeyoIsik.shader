// Sokak lambalarinin hale ve yere dusen isik halkasi. Yuzlerce ayri nesne yerine birkac birlesik mesh.
Shader "Ceyo/Isik"
{
    Properties { _Color ("Renk", Color) = (1,0.72,0.4,1) _Guc ("Guc", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One One
        ZWrite Off
        Cull Off
        Offset -1, -1
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "CeyoOrtak.cginc"
            half4 _Color;
            half _Guc;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float2 ek : TEXCOORD1; half4 renk : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float3 uv : TEXCOORD0; half3 renk : COLOR; };
            v2f vert (appdata v)
            {
                v2f o;
                float3 vp = UnityObjectToViewPos(v.vertex.xyz);
                vp.xy += (v.uv - 0.5) * 2.0 * v.ek.x;            // ek.x > 0: kameraya donuk hale
                o.pos = mul(UNITY_MATRIX_P, float4(vp, 1.0));
                o.uv = float3(v.uv * 2.0 - 1.0, v.ek.y * (1.0 - CeyoSisMiktari(length(vp))));
                o.renk = v.renk.rgb;
                return o;
            }
            half4 frag (v2f i) : SV_Target
            {
                half a = saturate(1.0 - length(i.uv.xy));
                a = a * a * (0.35 + 0.65 * a * a);
                return half4(_Color.rgb * i.renk * (a * i.uv.z * _Guc), 0);
            }
            ENDCG
        }
    }
}
