Shader "GDD/Campania/CaminoSubterraneoMarca"
{
    // Marca del atajo subterraneo (MarcaCaminoSubterraneo). Sin textura:
    // - sin recorrer: grietas cortadas, tenues, dentro de la vision de la caravana;
    // - recorrido: cicatriz oscura continua, visible tambien fuera de la vision (como los caminos usados).
    // uv.x = distancia a lo largo del camino (unidades de mundo), uv.y = 0..1 a lo ancho,
    // alpha del color de vertice = fundido junto a los nodos.
    Properties
    {
        _Color ("Color grietas", Color) = (0.11, 0.075, 0.05, 0.62)
        _ColorCicatriz ("Color cicatriz", Color) = (0.075, 0.05, 0.035, 0.8)
        _Frecuencia ("Grietas por unidad", Float) = 2.2
        [HideInInspector] _Recorrido ("Recorrido", Float) = 0
        [HideInInspector] _Resaltado ("Resaltado", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent-30"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
        }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Color;
            fixed4 _ColorCicatriz;
            float _Frecuencia;
            half _Recorrido;
            half _Resaltado;

            // Valores globales actualizados por NieblaGuerraCaravana (mismos que CaminoVision).
            float4 _CaminoVisionPantalla;
            float _CaminoVisionSuavizado;
            float _CaminoVisionActiva;
            float _CaminoVisionDebug;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 screenPos : TEXCOORD1;
                fixed4 color : COLOR;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.screenPos = ComputeScreenPos(o.pos);
                o.color = v.color;
                return o;
            }

            float hash1(float n)
            {
                return frac(sin(n * 127.1) * 43758.5453);
            }

            float ruido1(float x)
            {
                float i = floor(x);
                float f = frac(x);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(hash1(i), hash1(i + 1.0), f);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float s = i.uv.x;
                float v = i.uv.y * 2.0 - 1.0;

                // Punteado de la conexión conocida, independiente del radio de visión.
                if (_Resaltado > .5)
                {
                    float x = (frac(s + .5) - .5) * .305;
                    float radio = length(float2(x, v * .115));
                    float aa = clamp(fwidth(radio)*.55, .003, .027);
                    float punto = 1 - smoothstep(.071-aa,.071+aa,radio);
                    float borde = 1 - smoothstep(.091-aa,.091+aa,radio);
                    return fixed4(lerp(float3(.45,.41,.34),float3(.002,.002,.002),punto),
                                  max(punto,.88*borde));
                }

                // Linea central que serpentea un poco, con grosor variable.
                float centro = (ruido1(s * 3.1) - 0.5) * 0.45 + (ruido1(s * 11.7 + 5.0) - 0.5) * 0.12;
                float d = abs(v - centro);
                float grosor = 0.16 + 0.14 * ruido1(s * 6.3 + 2.0);
                float grieta = 1.0 - smoothstep(grosor * 0.55, grosor, d);

                // Tramos cortados: la grieta aparece y desaparece a lo largo del camino.
                float g = frac(s * _Frecuencia + ruido1(s * 1.3) * 0.45);
                float tramo = smoothstep(0.0, 0.1, g) * (1.0 - smoothstep(0.52, 0.66, g));
                float sinRecorrer = grieta * tramo;

                // Cicatriz: banda oscura continua de borde irregular con la grieta marcada adentro.
                float bordeBanda = 0.62 + (ruido1(s * 4.7 + 9.0) - 0.5) * 0.3;
                float banda = 1.0 - smoothstep(bordeBanda * 0.7, bordeBanda, abs(v - centro * 0.6));
                float cicatriz = max(banda * 0.65, grieta);

                half recorrido = saturate(_Recorrido);
                float forma = lerp(sinRecorrer, cicatriz, recorrido);

                fixed3 color = lerp(_Color.rgb, _ColorCicatriz.rgb, recorrido);
                float alphaBase = lerp(_Color.a, _ColorCicatriz.a * (_Color.a / 0.62), recorrido);

                // Mascara de vision (igual que CaminoVision, pero con fundido en vez de recorte).
                float2 uvPantalla = i.screenPos.xy / max(i.screenPos.w, 0.0001);
                float2 radios = max(_CaminoVisionPantalla.zw, float2(0.0001, 0.0001));
                float distancia = length((uvPantalla - _CaminoVisionPantalla.xy) / radios);
                float suavizado = clamp(_CaminoVisionSuavizado, 0.001, 0.45);
                float dentroVision = 1.0 - smoothstep(1.0 - suavizado, 1.0 + suavizado, distancia);
                float visible = max(dentroVision, recorrido);
                visible = lerp(visible, 1.0, saturate(_CaminoVisionDebug));
                visible = lerp(1.0, visible, saturate(_CaminoVisionActiva));

                float alpha = saturate(forma * alphaBase * visible * i.color.a);
                return fixed4(color, alpha);
            }
            ENDCG
        }
    }

    Fallback Off
}
