// Version para calidades Baja y Media de "Sprites carbonizados". Usa Lambert para que los arboles
// entren en el pase diferido de la camara de campaña: se dibujan agrupados aunque haya muchas luces
// de fuego cerca. El nombre debe terminar en "Sprites carbonizados" (FondoBosqueArdiente lo usa).
Shader "Campania/Bosque Ardiente/Ligero/Sprites carbonizados"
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
        // noforwardadd: sin redibujar cada árbol por cada luz puntual.
        #pragma surface surf Lambert alphatest:_Cutoff addshadow noforwardadd
        #pragma target 3.0
        sampler2D _MainTex;
        // Compresion del sol segun la hora; la fija AmbienteBosqueArdiente (en diferido no se puede por luz).
        half _CompresionSolArbol;
        // Tinte de las luces del borde trasero (y, z, alcance, fuerza); lo fija FondoBosqueArdiente.
        float4 _ResplandorBordeArbol;
        struct Input { float2 uv_MainTex; float3 worldPos; };

        void surf(Input i, inout SurfaceOutput o)
        {
            half4 sprite = tex2D(_MainTex, i.uv_MainTex);
            half tono = dot(sprite.rgb, half3(.23,.69,.08));
            half3 corteza = lerp(sprite.rgb, tono.xxx, .50) * half3(.112,.100,.094);
            o.Albedo = corteza * _CompresionSolArbol;
            half distancia = smoothstep(23, 48, distance(i.worldPos, _WorldSpaceCameraPos));
            // Repone la luz ambiente que se pierde al comprimir el albedo.
            o.Emission = corteza * (lerp(.051, .075, distancia)
                + UNITY_LIGHTMODEL_AMBIENT.rgb * max(0, .76 - _CompresionSolArbol));
            float2 alBorde = (i.worldPos.yz - _ResplandorBordeArbol.xy) / max(.01, _ResplandorBordeArbol.z);
            half cercania = saturate(1 - dot(alBorde, alBorde));
            o.Emission += corteza * half3(1, .1, .01) * (_ResplandorBordeArbol.w * cercania * cercania);
            o.Alpha = sprite.a;
        }
        ENDCG
    }
    FallBack Off
}
