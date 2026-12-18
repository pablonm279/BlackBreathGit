Shader "UI/BlackBreath/BrumaCarga"
{
    Properties
    {
        [PerRendererData] _MainTex ("Textura UI", 2D) = "white" {}
        _Tiempo ("Tiempo", Float) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct Entrada
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct Interpolado
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                float alpha : COLOR;
            };

            float _Tiempo;

            Interpolado vert(Entrada entrada)
            {
                Interpolado salida;
                salida.vertex = UnityObjectToClipPos(entrada.vertex);
                salida.uv = entrada.uv;
                salida.alpha = entrada.color.a;
                return salida;
            }

            float Hash(float2 celda)
            {
                float3 p = frac(celda.xyx * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float RuidoSuave(float2 p)
            {
                float2 celda = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float abajo = lerp(Hash(celda), Hash(celda + float2(1, 0)), f.x);
                float arriba = lerp(Hash(celda + float2(0, 1)), Hash(celda + 1.0), f.x);
                return lerp(abajo, arriba, f.y);
            }

            float4 frag(Interpolado i) : SV_Target
            {
                float2 centrada = i.uv - 0.5;
                float2 p = centrada * float2(_ScreenParams.x / _ScreenParams.y, 1.0);
                float2 deriva = _Tiempo * float2(0.055, 0.014);
                float curva = RuidoSuave(p * 1.65 + float2(6.8, 1.3) - deriva * 0.5) - 0.5;
                p = p * float2(1.35, 2.8) + float2(0.0, curva * 1.4);
                float capaAncha = RuidoSuave(p + float2(3.4, 5.9) - deriva);
                float capaFina = RuidoSuave(p * float2(1.65, 1.3) + float2(9.2, 4.1) + deriva * 0.7);
                float densidad = smoothstep(0.14, 0.87, lerp(capaAncha, capaFina, 0.32));
                float2 borde = centrada * float2(1.32, 1.60);
                float vineta = 1.0 - smoothstep(0.06, 0.99, dot(borde, borde));
                float altura = lerp(0.57, 1.0, smoothstep(0.12, 0.63, i.uv.y));
                float3 tono = float3(5.0, 10.0, 8.0) + float3(12.0, 27.0, 20.0) * (densidad * vineta * altura);

                // Tramado fijo inferior a un nivel de color para suavizar las bandas en las sombras.
                float trama = frac(52.9829189 * frac(dot(floor(i.vertex.xy), float2(0.06711056, 0.00583715)))) - 0.5;
                float3 rgb = (tono + trama) / 255.0;
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    rgb = lerp(rgb / 12.92, pow(saturate((rgb + 0.055) / 1.055), 2.4), step(0.04045, rgb));
                #endif
                return float4(rgb * i.alpha, i.alpha);
            }
            ENDCG
        }
    }
}
