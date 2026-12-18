Shader "Campania/Bosque Ardiente/FuegoMapa"
{
    Properties
    {
        _Reloj ("Tiempo", Float) = 0
        _BrilloLlama ("Brillo de la llama", Float) = 1
        _RitmoLlama ("Ritmo de la llama", Float) = 0.28672
        _Espectral ("Llama espectral", Range(0,1)) = 0
        _Flipbook ("Flipbook de llama (16x4)", 2D) = "black" {}
        _UsarFlipbook ("Usar flipbook", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent+2" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float _Reloj, _BrilloLlama, _Espectral, _RitmoLlama, _UsarFlipbook;
            sampler2D _Flipbook;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            // Hoja de 16x4 cuadros; el primero está arriba a la izquierda.
            half4 Cuadro(float indice, float2 uv)
            {
                float n = fmod(indice, 64);
                float fila = floor(n / 16);
                float columna = n - fila * 16;
                return tex2D(_Flipbook, float2((columna + uv.x) / 16, 1 - (fila + 1 - uv.y) / 4));
            }

            half4 LlamaFlipbook(v2f i)
            {
                float y = saturate(i.uv.y);
                float u = i.uv.x;
                float x = frac(i.color.r * 37.3) > .5 ? 1 - u : u;
                float fase = frac(i.color.r * 13.7);
                float n = _Reloj * (15 + 8 * fase) + fase * 64;
                float onda = sin(_Reloj*4.4 + fase*6.28 - y*5.7);
                x += y*y*(.056*onda+.035);
                float2 uv = float2(clamp(x, .015, .985), clamp(y, .01, .99));
                half4 muestra = lerp(Cuadro(floor(n), uv), Cuadro(floor(n) + 1, uv), frac(n));
                // La imagen solo aporta forma y temperatura: el color sigue la rampa de la zona, sin blanco.
                half calor = saturate(dot(muestra.rgb, half3(.3, .55, .15)) * 1.12
                    + .28*(1-y) - .16*i.color.g - .14*y);
                half3 tono = lerp(half3(.59,.009,.001), half3(1.65,.17,.009), smoothstep(.07,.52,calor));
                tono = lerp(tono, half3(2.18,.81,.17), smoothstep(.53,.94,calor));
                half borde = 1-smoothstep(.34,.50,abs(x-.5));
                half a = saturate(borde * muestra.a * smoothstep(.015,.20,y-abs(x-.5)*.14) * (1 - smoothstep(.86,1,y)) * i.color.a * .94);
                half3 energia = half3(1.24,.18,.019) * calor * a * .30;
                return half4((tono * a + energia) * _BrilloLlama, a * .83);
            }

            half4 frag(v2f i) : SV_Target
            {
                if (_UsarFlipbook > .5 && _Espectral < .5) return LlamaFlipbook(i);
                half edad = i.color.g;
                float fase = i.color.r * 28.1;
                float y = saturate(i.uv.y);
                float x = i.uv.x * 2 - 1;
                float t = _Reloj * lerp(3.7, 2.0, _Espectral) * _RitmoLlama + fase;
                float curvatura = y * (.15 + sin(t + y * 5.0) * .071 + sin(-t * 1.7 + y * 9.5) * .026);
                float ancho = lerp(.87, .22, y) * lerp(1, .66, edad);
                // El frente cálido se desgarra en puntas de altura desigual.
                float calido = 1 - _Espectral;
                float lengua = sin(t*.72 + y*7.2) * .047 + sin(t*1.23 - y*13.0) * .025;
                curvatura += calido * y * y * lengua;
                ancho *= 1 + calido * y * .072 * sin(t*.53 + y*8.2);
                float distancia = abs(x - curvatura) / ancho;
                float perfil = smoothstep(1.12, .23, distancia)
                    * smoothstep(0, .16, y) * (1 - smoothstep(.60,1,y));
                perfil *= lerp(1, .79 + .21 * saturate(.65 + lengua * 3), calido * smoothstep(.37,.80,y));
                float nucleo = smoothstep(.73,.06,distancia) * (1 - smoothstep(.24,.78,y));
                half a = saturate((perfil * .64 + nucleo * .20) * i.color.a);
                half calor = saturate((1-edad) * .59 + nucleo * .46 - y * .22);
                half rojo = (1 - smoothstep(.12,.61,y)) * (.42 + .58*(1-nucleo));
                half3 brasa = lerp(half3(.94,.018,.003), half3(1.83,.23,.022), calor);
                brasa = lerp(brasa, half3(1.35,.058,.007), rojo * .53);
                brasa = lerp(brasa, half3(2.22,.74,.21), smoothstep(.67,1,calor) * nucleo);
                half3 espectro = lerp(half3(.010,.18,.29), half3(.19,1.21,1.64), calor);
                espectro = lerp(espectro, half3(.53,1.35,1.66), nucleo * .34);
                half3 tono = lerp(brasa, espectro, _Espectral);
                // Halo dentro de la lengua, con un núcleo que se suma a la luz de las partículas vecinas.
                half halo = (1 - smoothstep(.23,1.37,distancia)) * smoothstep(.04,.19,y)
                    * (1 - smoothstep(.40,.86,y)) * i.color.a;
                half energia = calido * (halo*.23 + nucleo*a*.34);
                return half4((tono * a + half3(1.24,.18,.019) * energia) * _BrilloLlama, a * lerp(1,.83,calido));
            }
            ENDCG
        }
    }
}
