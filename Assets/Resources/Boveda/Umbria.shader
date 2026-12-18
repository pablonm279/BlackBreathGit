Shader "Hidden/GDD/Campania/Nedukazal/Umbria"
{
    Properties
    {
        _MainTex ("Escena", 2D) = "white" {}
        _FogColor ("Color", Color) = (0.001, 0.0014, 0.0023, 0.975)
        _HistoryTex ("Historial mundial", 2D) = "black" {}
        _VisionScreen ("Centro UV y radios", Vector) = (0.5, 0.5, 0.2, 0.14)
        _VisionFeather ("Suavizado del borde", Float) = 0.12
        _HistoryBounds ("Origen XZ e inversa de tamaño", Vector) = (0, 0, 1, 1)
        _HistoryStrength ("Claridad del historial", Range(0, 1)) = 0.50
        _Opacity ("Opacidad", Range(0, 1)) = 1
        _EdgeParams ("Borde vivo", Vector) = (0.085, 0.045, 1, 0)
        _EdgeTime ("Tiempo del borde", Float) = 0
        _EdgeWave ("Onda de apertura", Vector) = (1, 0, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        Cull Off
        ZWrite Off
        ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "UnityCG.cginc"
            #include "../NieblaGuerraEmision.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            sampler2D _HistoryTex;
            fixed4 _FogColor;
            float4 _VisionScreen;
            float _VisionFeather;
            float4 _HistoryBounds;
            float _HistoryStrength;
            float _Opacity, _EdgeTime;
            float4 _EdgeWave;
            float4x4 _InverseViewProjection;
            float _AlturaVision, _Masacre;

            v2f vert(appdata entrada)
            {
                v2f salida;
                salida.vertex = UnityObjectToClipPos(entrada.vertex);
                salida.uv = entrada.uv;
                return salida;
            }

            fixed4 frag(v2f entrada) : SV_Target
            {
                float2 uv = entrada.uv;
#if UNITY_UV_STARTS_AT_TOP
                if (_MainTex_TexelSize.y < 0.0)
                {
                    uv.y = 1.0 - uv.y;
                }
#endif

                fixed4 escena = tex2D(_MainTex, uv);
                float profundidad = SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, uv);
                // El suelo sin pase de sombras no siempre aporta profundidad. Reconstruir
                // el punto sobre el plano de la caravana para consultar el historial.
#if defined(UNITY_REVERSED_Z)
                bool sinFondo=profundidad<=.00001;
#else
                bool sinFondo=profundidad>=.99999;
                profundidad=lerp(UNITY_NEAR_CLIP_VALUE,1.0,profundidad);
#endif
                float2 ndc=uv*2-1;
                float4 mundo=mul(_InverseViewProjection,float4(ndc,sinFondo?.52:profundidad,1));
                float3 p=mundo.xyz/mundo.w;
                if(sinFondo){
                    float4 otro=mul(_InverseViewProjection,float4(ndc,.82,1));
                    float3 eje=otro.xyz/otro.w-p;
                    p+=eje*clamp((_AlturaVision-p.y)/(abs(eje.y)>.00001?eje.y:.00001),-10000,10000);
                }
                float2 mundoXZ=p.xz;
                float2 radiosPantalla = max(_VisionScreen.zw, float2(0.001, 0.001));
                float suavizado = clamp(_VisionFeather, 0.001, 0.45);
                float distancia = length((uv - _VisionScreen.xy) / radiosPantalla);
                // Variación mínima en la penumbra. La máscara de caminos mantiene su radio lógico.
                float ondas=sin(mundoXZ.x*1.6+_EdgeTime*.29)*sin(mundoXZ.y*1.95-_EdgeTime*.16);
                distancia+=ondas*.012;
                suavizado=max(suavizado,.135);
                float visibleAhora = 1.0 - smoothstep(
                    1.0 - min(suavizado*1.75, .52),
                    1.0 + suavizado,
                    distancia);

                float progresoOnda = saturate(_EdgeWave.x);
                float centroOnda = 1.0 + progresoOnda * 0.22;
                float anchoOnda = lerp(0.032, 0.065, progresoOnda);
                float onda = 1.0 - smoothstep(
                    anchoOnda,
                    anchoOnda * 2.15,
                    abs(distancia - centroOnda));
                visibleAhora = max(visibleAhora, onda * _EdgeWave.y * 0.36);

                float2 uvHistorial =
                    (mundoXZ - _HistoryBounds.xy) * _HistoryBounds.zw;
                float dentroHistorial =
                    step(0.0, uvHistorial.x) * step(uvHistorial.x, 1.0)
                    * step(0.0, uvHistorial.y) * step(uvHistorial.y, 1.0);
                float explorado = tex2D(_HistoryTex, saturate(uvHistorial)).r
                    * dentroHistorial
                    * _HistoryStrength;
                float cantidadNiebla = 1.0 - max(visibleAhora, explorado);

                float alpha = saturate(
                    _FogColor.a * _Opacity * cantidadNiebla);
                float3 velado=AplicarNiebla(escena.rgb,_FogColor.rgb,alpha,uv);
                // Las brasas lejanas quedan apenas insinuadas. Los marcadores siguen legibles.
                float nodo=tex2D(_MascaraSobreNiebla,uv).r*_CapasSobreNiebla;
                float3 oscuro=lerp(escena.rgb,_FogColor.rgb,alpha);
                float3 colorMapa=lerp(velado,oscuro,.83*(1-saturate(nodo)));
                // Bruma anclada al mapa, sin cambiar el alcance de la caravana.
                float deriva=sin(mundoXZ.x*.31+mundoXZ.y*.47+_EdgeTime*.21);
                float brillo=.5+.5*sin(mundoXZ.y*.83+deriva*1.8-_EdgeTime*.32);
                float bruma=_Masacre*(.52+.48*brillo)*(.52+.48*alpha)*(1-saturate(nodo));
                colorMapa+=float3(.012,.00065,.00085)*bruma;
                return fixed4(colorMapa,escena.a);
            }
            ENDCG
        }
    }

    Fallback Off
}

