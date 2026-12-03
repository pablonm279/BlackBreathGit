#ifndef GDD_NIEBLA_GUERRA_EMISION
#define GDD_NIEBLA_GUERRA_EMISION

// Cuanta niebla de guerra se levanta sobre un pixel que emite luz propia (llamas,
// brasas, luces espectrales y demas VFX). Solo pasan los colores a la vez brillantes
// y saturados: terreno, madera, humo y nieve siguen oscureciendose.
// Los umbrales estan en espacio lineal.
float LuzPropia(float3 color)
{
    float maximo = max(color.r, max(color.g, color.b));
    float minimo = min(color.r, min(color.g, color.b));
    float saturacion = (maximo - minimo) / max(maximo, 0.001);
    return smoothstep(0.28, 0.85, maximo) * smoothstep(0.55, 0.82, saturacion);
}

// Fraccion de niebla que queda sobre el pixel. 0.9: la llama mas intensa conserva
// apenas un velo para seguir perteneciendo a la zona sin explorar.
float NieblaSobreLuz(float3 color)
{
    return 1.0 - LuzPropia(color) * 0.9;
}

// Capas que NieblaGuerraCaravanaRender arma antes de este paso.
sampler2D _MascaraSobreNiebla; // r: silueta de los marcadores de nodos.
sampler2D _AlientoSobreNiebla; // Aliento Negro aislado, con alpha premultiplicado.
float _CapasSobreNiebla;

// Mezcla la niebla debajo del Aliento (se separa su aporte, se oscurece lo que
// queda y se vuelve a sumar) y respeta luces propias y marcadores de nodos.
float3 AplicarNiebla(float3 escena, float3 colorNiebla, float cantidad, float2 uv)
{
    float4 aliento = tex2D(_AlientoSobreNiebla, uv) * _CapasSobreNiebla;
    float marcador = saturate(tex2D(_MascaraSobreNiebla, uv).r) * _CapasSobreNiebla;
    float3 debajo = max(escena - aliento.rgb, 0.0);
    cantidad *= NieblaSobreLuz(debajo) * (1.0 - marcador);
    return lerp(debajo, colorNiebla * (1.0 - saturate(aliento.a)), cantidad) + aliento.rgb;
}

#endif
