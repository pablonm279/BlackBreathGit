Shader "Campania/Bosque Ardiente/Sprites carbonizados"
{
    Properties
    {
        _MainTex ("Corteza y silueta", 2D) = "white" {}
        _Cutoff ("Recorte de alfa", Range(0,1)) = .44
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Cull Off
        LOD 150
        CGPROGRAM
        // noforwardadd: las luces puntuales del fuego no redibujan cada árbol (miles de draw calls); llegan solo como luz por vértice.
        #pragma surface surf Corteza alphatest:_Cutoff addshadow fullforwardshadows noforwardadd
        #pragma target 3.0
        sampler2D _MainTex;
        struct Input { float2 uv_MainTex; float3 worldPos; };

        half4 LightingCorteza(SurfaceOutput superficie, UnityGI gi)
        {
            half3 luz = gi.light.color;
            #if defined(USING_DIRECTIONAL_LIGHT) || defined(DIRECTIONAL) || defined(DIRECTIONAL_COOKIE)
                half pico = max(luz.r, max(luz.g, luz.b));
                luz *= .91 / (1 + .19 * max(0, pico - 1));
            #endif
            half incidencia = dot(superficie.Normal, gi.light.dir);
            #if defined(POINT) || defined(POINT_COOKIE)
                // Los sprites reciben la luz del fuego por ambos lados.
                incidencia = lerp(.32, .87, abs(incidencia));
                luz *= 4.0;
            #endif
            half3 difusa = luz * saturate(incidencia);
            #ifdef UNITY_LIGHT_FUNCTION_APPLY_INDIRECT
                difusa += gi.indirect.diffuse * .76;
            #endif
            return half4(superficie.Albedo * difusa, superficie.Alpha);
        }

        void LightingCorteza_GI(SurfaceOutput superficie, UnityGIInput data, inout UnityGI gi)
        {
            LightingLambert_GI(superficie, data, gi);
        }

        void surf(Input i, inout SurfaceOutput o)
        {
            half4 sprite = tex2D(_MainTex, i.uv_MainTex);
            half tono = dot(sprite.rgb, half3(.23,.69,.08));
            // Siluetas casi negras: contrastan con el suelo y los senderos de ceniza clara.
            o.Albedo = lerp(sprite.rgb, tono.xxx, .50) * half3(.112,.100,.094);
            // Una luz difusa tenue separa las siluetas del fondo sin aclarar el suelo.
            half distancia = smoothstep(23, 48, distance(i.worldPos, _WorldSpaceCameraPos));
            o.Emission = o.Albedo * lerp(.051, .075, distancia);
            o.Alpha = sprite.a;
        }
        ENDCG
    }
    FallBack Off
}
