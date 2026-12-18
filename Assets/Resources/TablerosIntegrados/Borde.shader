Shader "TablerosIntegrados/Borde"
{
  Properties
  {
    _Color ("Color funcional", Color) = (1,1,1,1)
    _BaseColor ("Compatibilidad con hover", Color) = (1,1,1,1)
    _EmissionColor ("Pulso del estado actual", Color) = (0,0,0,1)
    _UsarColorVertice ("Color por vertice en barras", Float) = 0
    _DibujarCasilla ("Dibujar casilla", Float) = 0
    _TipoCasilla ("Estado de la casilla", Float) = 0
  }
  SubShader
  {
    Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
    Blend SrcAlpha OneMinusSrcAlpha
    ZWrite Off
    Cull Off
    Pass
    {
      CGPROGRAM
      #pragma vertex vert
      #pragma fragment frag
      #include "UnityCG.cginc"
      struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
      struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
      fixed4 _Color;
      half4 _EmissionColor;
      float _UsarColorVertice, _DibujarCasilla, _TipoCasilla;
      v2f vert(appdata v)
      {
        v2f o; o.pos = UnityObjectToClipPos(v.vertex);
        o.color = lerp(fixed4(1,1,1,1),v.color,_UsarColorVertice);
        o.uv = v.uv;
        return o;
      }
      // Distancia en pixeles a dos pinceladas que se afinan hacia los extremos.
      float esquina(float2 p, float2 largo, float ancho)
      {
        float2 t = saturate(p / largo);
        float2 grosor = ancho * (1-t) * (1-t*.32);
        float2 brazos = max(abs(p.yx)-grosor, p-largo);
        return max(min(brazos.x,brazos.y), -min(p.x,p.y)-ancho*.6);
      }

      fixed4 frag(v2f i) : SV_Target
      {
        fixed4 color = fixed4(saturate(_Color.rgb+_EmissionColor.rgb*.16),_Color.a)*i.color;
        // Barras, marcas del tutorial y material transparente de la base.
        if (_DibujarCasilla < .5) return color;

        float2 tam = 1 / max(fwidth(i.uv), .0001);
        float2 p = (.46 - abs(i.uv-.5)) * tam;
        float escala = clamp(tam.x/135, .78, 1.5);
        bool turno = _TipoCasilla == 4;
        bool reposo = _TipoCasilla == 0 || _TipoCasilla == 5;
        float d;
        float luz = 0;
        float3 tonoLuz = color.rgb;
        if (turno)
        {
          // Filete cerrado, esquinas recortadas y rombo en el borde delantero.
          float marco = min(min(p.x,p.y), (p.x+p.y-4*escala)*.7071);
          float rombo = abs(i.uv.x-.5)*tam.x*.58 + abs(i.uv.y-.04)*tam.y;
          d = min(abs(marco)-escala, rombo-min(3.4*escala,.04*tam.y));
          float2 delta = (i.uv-.5)*float2(3.5,3.9);
          tonoLuz *= float3(1,.55,.24);
          luz = .59*exp2(-dot(delta,delta)*1.7) + .20*exp2(-abs(marco)*.5);
        }
        else
        {
          float2 largo = tam * (reposo ? .19 : .32);
          d = esquina(p,largo,(reposo ? 1.42 : 2.15)*escala);
          if (_TipoCasilla == 2)
          {
            // Doble trazo legible incluso durante el pulso blanco del puntero.
            float separacion = 4.6*escala;
            d = min(d, esquina(p-separacion,largo*.67,1.55*escala));
          }
          if (!reposo) luz = .24*exp2(-max(0,d)*.58);
        }

        // Contraste local sobre nieve y tierra sin oscurecer el centro de las casillas.
        float tinta = 1-smoothstep(-.68,.68,d);
        float sombra = (1-smoothstep(.12,1.65,d)) * (reposo ? .72 : .60);
        // El perfil gris de la casilla ocupada separa la tinta negra del suelo de cueva.
        float3 perfil = _TipoCasilla == 5 ? float3(.14,.13,.12) : float3(.011,.009,.012);
        float margen = min(p.x+.04*tam.x,p.y+.04*tam.y);
        luz *= smoothstep(0,3*escala,margen);
        float3 rgb = lerp(tonoLuz*luz,perfil,sombra);
        float alfa = lerp(luz,1,sombra);
        rgb = lerp(rgb,color.rgb,tinta);
        alfa = lerp(alfa,1,tinta);
        return fixed4(rgb/max(alfa,.0001),alfa*color.a);
      }
      ENDCG
    }
  }
  Fallback Off
}
