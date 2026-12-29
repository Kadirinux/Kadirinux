// Modellerin rengi köşelerdedir, doku yoktur. İnsanlar aynı ağı paylaşır, renkleri _Tint ile ayrılır.
Shader "Yawa/TownPaint"
{
    Properties
    {
        _Tint ("Renk", Color) = (1, 1, 1, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }

        CGPROGRAM
        #pragma surface surf Lambert addshadow
        #pragma target 3.0
        #pragma multi_compile_instancing

        struct Input
        {
            float4 color : COLOR;
        };

        UNITY_INSTANCING_BUFFER_START(Props)
            UNITY_DEFINE_INSTANCED_PROP(fixed4, _Tint)
        UNITY_INSTANCING_BUFFER_END(Props)

        void surf (Input IN, inout SurfaceOutput o)
        {
            fixed3 paint = IN.color.rgb;
            // Unity köşe rengini dönüştürmez; palet sRGB, proje doğrusal renk uzayında.
            #ifndef UNITY_COLORSPACE_GAMMA
            paint = GammaToLinearSpace(paint);
            #endif
            o.Albedo = paint * UNITY_ACCESS_INSTANCED_PROP(Props, _Tint).rgb;
        }
        ENDCG
    }
    Fallback "VertexLit"
}
