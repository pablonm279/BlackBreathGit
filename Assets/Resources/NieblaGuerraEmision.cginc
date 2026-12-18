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
sampler2D _MascaraSobreNiebla; // R marcadores, G cuevas, B hover compartido.
float4 _MascaraSobreNiebla_TexelSize;
sampler2D _AlientoSobreNiebla; // Aliento Negro aislado, con alpha premultiplicado.
float _CapasSobreNiebla;

// Mezcla la niebla debajo del Aliento (se separa su aporte, se oscurece lo que
// queda y se vuelve a sumar) y respeta luces propias y marcadores de nodos.
float3 AplicarNiebla(float3 escena, float3 colorNiebla, float cantidad, float2 uv)
{
    float4 aliento = tex2D(_AlientoSobreNiebla, uv) * _CapasSobreNiebla;
    float3 mascara = saturate(tex2D(_MascaraSobreNiebla, uv).rgb) * _CapasSobreNiebla;
    float marcador = mascara.r;
    float3 debajo = max(escena - aliento.rgb, 0.0);
    cantidad *= NieblaSobreLuz(debajo) * (1.0 - marcador);
    float3 compuesto = lerp(debajo, colorNiebla * (1.0 - saturate(aliento.a)), cantidad) + aliento.rgb;
    UNITY_BRANCH if (mascara.g > .01)
    {
        // Borde interior de la silueta completa, sin marcar cada piedra o abrir el mapa.
        float2 d = _MascaraSobreNiebla_TexelSize.xy * (.86 + .48*mascara.b);
        float2 dx = float2(d.x,0), dy = float2(0,d.y);
        float vecinos = tex2Dlod(_MascaraSobreNiebla,float4(uv+dx,0,0)).g
                      + tex2Dlod(_MascaraSobreNiebla,float4(uv-dx,0,0)).g
                      + tex2Dlod(_MascaraSobreNiebla,float4(uv+dy,0,0)).g
                      + tex2Dlod(_MascaraSobreNiebla,float4(uv-dy,0,0)).g;
        float borde = saturate((4-vecinos)*.82);
        float pulso = .87 + .13*sin(_Time.y*2.6);
        compuesto += float3(1,.54,.17)*mascara.g*(.009 + .024*mascara.b
            + borde*(.093*pulso + .51*mascara.b));
    }
    return compuesto;
}

#endif
