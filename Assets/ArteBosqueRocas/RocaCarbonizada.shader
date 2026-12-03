Shader "Black Breath/Campania/Roca carbonizada"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite de pizarra", 2D) = "white" {}
        _Cutoff ("Recorte de alfa", Range(0,1)) = .37
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" "CanUseSpriteAtlas"="False" }
        Cull Off
        LOD 150

        CGPROGRAM
        #pragma surface surf Pizarra alphatest:_Cutoff addshadow fullforwardshadows noambient
        #pragma target 3.0
        sampler2D _MainTex;

        struct Input
        {
            float2 uv_MainTex;
        };

        half4 LightingPizarra(SurfaceOutput s, half3 lightDir, half atten)
        {
            half pico = max(_LightColor0.r, max(_LightColor0.g, _LightColor0.b));
            half3 luz = _LightColor0.rgb / max(1.0h, pico / .88h);
            half incidencia = lerp(.45h, 1.0h, abs(dot(s.Normal, lightDir)));
            #if defined(POINT) || defined(POINT_COOKIE)
                incidencia *= 1.65h;
            #endif
            return half4(s.Albedo * luz * incidencia * saturate(atten), s.Alpha);
        }

        void surf(Input IN, inout SurfaceOutput o)
        {
            half4 sprite = tex2D(_MainTex, IN.uv_MainTex);
            o.Albedo = sprite.rgb * half3(.57, .59, .60);
            o.Emission = o.Albedo * .095;
            o.Alpha = sprite.a;
        }
        ENDCG
    }
    FallBack Off
}
