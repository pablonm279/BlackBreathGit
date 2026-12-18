Shader "UI/Bitacora/Grafito"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        _TintaDesdeVertice ("Use UI ink color", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "CanUseSpriteAtlas" = "True" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct Entrada
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            struct Varying
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 posicionUI : TEXCOORD1;
                fixed4 color : COLOR;
            };

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float4 _ClipRect;
            float _TintaDesdeVertice;

            Varying vert(Entrada v)
            {
                Varying o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.posicionUI = v.vertex.xy;
                o.color = v.color;
                return o;
            }

            float Luminosidad(float3 color)
            {
                #if !defined(UNITY_COLORSPACE_GAMMA)
                color = LinearToGammaSpace(color);
                #endif
                return dot(color, float3(0.299, 0.587, 0.114));
            }

            float MuestraTonal(float4 muestra, float luzCentral)
            {
                return lerp(luzCentral, Luminosidad(muestra.rgb), muestra.a);
            }

            float Trazo(float distancia, float periodo, float ancho)
            {
                float centro = abs(frac(distancia / periodo + 0.5) - 0.5) * periodo;
                return 1.0 - smoothstep(ancho * 0.35, ancho, centro);
            }

            fixed4 frag(Varying i) : SV_Target
            {
                fixed4 sprite = tex2D(_MainTex, i.uv);
                // A escala de ficha, un píxel de pantalla abarca varios texels del sprite.
                float2 paso = max(_MainTex_TexelSize.xy, fwidth(i.uv) * 0.84);
                float4 izquierda = tex2D(_MainTex, i.uv - float2(paso.x, 0));
                float4 derecha = tex2D(_MainTex, i.uv + float2(paso.x, 0));
                float4 abajo = tex2D(_MainTex, i.uv - float2(0, paso.y));
                float4 arriba = tex2D(_MainTex, i.uv + float2(0, paso.y));

                float central = Luminosidad(sprite.rgb);
                float luzIzq = MuestraTonal(izquierda, central);
                float luzDer = MuestraTonal(derecha, central);
                float luzAbajo = MuestraTonal(abajo, central);
                float luzArriba = MuestraTonal(arriba, central);
                float luz = central * 0.42 + (luzIzq + luzDer + luzAbajo + luzArriba) * 0.145;

                float oscuridad = 1.0 - luz;
                float tono = pow(smoothstep(0.14, 0.9, oscuridad), 1.35);
                float bordeInterior = smoothstep(0.045, 0.31, length(float2(luzIzq - luzDer, luzAbajo - luzArriba)));
                float bordeExterior = saturate(sprite.a - min(min(izquierda.a, derecha.a), min(abajo.a, arriba.a)));

                // El papel queda visible en las luces y el segundo tramado sólo aparece en sombra profunda.
                float2 punto = i.vertex.xy;
                float veta = punto.x * 0.84 + punto.y * 0.54;
                float vetaCruzada = punto.x * -0.47 + punto.y * 0.88;
                float trama = Trazo(veta, 4.4, 0.7) * smoothstep(0.32, 0.78, oscuridad);
                float cruzada = Trazo(vetaCruzada, 5.8, 0.65) * smoothstep(0.68, 0.92, oscuridad);
                float opacidad = saturate(0.70 * tono + 0.24 * bordeInterior * lerp(0.2, 1.0, tono)
                    + 0.18 * bordeExterior + 0.12 * trama + 0.075 * cruzada);

                // Material del Bestiario: exactamente la tinta de texto de esa página.
                // Los materiales de Obituario y demás conservan el tono histórico.
                fixed3 tinta = lerp(fixed3(0.035, 0.031, 0.028), i.color.rgb, _TintaDesdeVertice);
                fixed4 resultado = fixed4(tinta, opacidad * sprite.a * i.color.a);
                #ifdef UNITY_UI_CLIP_RECT
                resultado.a *= UnityGet2DClipping(i.posicionUI, _ClipRect);
                #endif
                return resultado;
            }
            ENDCG
        }
    }
}

