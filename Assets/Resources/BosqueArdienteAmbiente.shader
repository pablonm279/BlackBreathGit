Shader "Campania/Bosque Ardiente/Ambiente"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _Modo ("1 humo, 2 brasa, 3 ceniza, 4 resplandor, 5 columna, 6 luz errante", Float) = 1
        _Reloj ("Tiempo de campaña", Float) = 0
        _Dia ("Luz diurna", Range(0,1)) = 1
        _Flipbook ("Flipbook de humo 8x8 (columnas)", 2D) = "black" {}
        _UsarFlipbook ("Usar flipbook en columnas", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        // Alfa premultiplicado para las particulas ambientales.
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
            // uv.zw solo lo envían las columnas con flipbook: edad (0-1) y azar fijo de la partícula.
            struct appdata { float4 vertex : POSITION; float4 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; float fase : TEXCOORD1; float2 vida : TEXCOORD2; };
            fixed4 _Color;
            sampler2D _Flipbook;
            float _Modo, _Reloj, _Dia, _UsarFlipbook;
            // Hoja de 8x8 cuadros; el primero está arriba a la izquierda.
            half4 CuadroHumo(float indice, float2 uv)
            {
                float n = fmod(indice, 64);
                float fila = floor(n / 8);
                float columna = n - fila * 8;
                return tex2D(_Flipbook, float2((columna + uv.x) / 8, 1 - (fila + 1 - uv.y) / 8));
            }
            float hash21(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float ruido(float2 p)
            {
                float2 a = floor(p), f = frac(p); f = f*f*(3-2*f);
                return lerp(lerp(hash21(a), hash21(a+float2(1,0)), f.x),
                    lerp(hash21(a+float2(0,1)), hash21(a+1), f.x), f.y);
            }
            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv.xy;
                o.vida = v.uv.zw;
                o.color = v.color * _Color;
                o.fase = dot(unity_ObjectToWorld._m03_m23, float2(1.73, 2.37));
                return o;
            }
            half4 frag(v2f i) : SV_Target
            {
                float2 p = i.uv * 2 - 1;
                float t = _Reloj + i.fase;
                if (_Modo > 5.5)
                {
                    float fase = i.color.r * 41.3;
                    float pulso = .77 + .16 * sin(_Reloj * 2.1 + fase)
                        + .07 * sin(_Reloj * 4.2 - fase * .7);
                    float radio = length(p);
                    float halo = pow(saturate(1-radio), 2.05);
                    float nucleo = exp2(-20 * dot(p,p));
                    half3 tono = lerp(half3(.13,.64,.91), half3(.36,.46,.93), i.color.g * .66);
                    half3 brillo = tono * halo * .52 + lerp(tono, half3(.72,.98,1), .62) * nucleo * .91;
                    return half4(brillo * i.color.a * pulso * lerp(1,.15,_Dia), 0);
                }
                if (_Modo > 4.5 && _UsarFlipbook > .5)
                {
                    // Jirones del flipbook: cada bocanada arranca en un cuadro propio y se retuerce al subir.
                    float n = i.vida.y * 64 + i.vida.x * 30;
                    float2 uv = clamp(.5 + (i.uv - .5) * .80, .01, .99);
                    half4 muestra = lerp(CuadroHumo(floor(n), uv), CuadroHumo(floor(n) + 1, uv), frac(n));
                    half3 pintado = muestra.rgb;
                    #ifndef UNITY_COLORSPACE_GAMMA
                    pintado = LinearToGammaSpace(pintado);
                    #endif
                    half grano = saturate(dot(pintado, half3(.33,.34,.33)) * 1.25);
                    float a5f = saturate(muestra.a * (1 - smoothstep(.62, 1.05, length(p))) * i.color.a * 1.45);
                    return half4(i.color.rgb * lerp(.55, 1.55, grano) * a5f, a5f);
                }
                if (_Modo > 4.5)
                {
                    // Columna de humo: bocanadas redondas y blandas con un poco de grano, pegadas unas a otras.
                    float r2 = dot(p,p);
                    float grano = ruido(p*2.3 + float2(t*.12, -t*.17)) * .55 + ruido(p*4.9 + 7.7 - t*.08) * .45;
                    float cuerpo = pow(saturate(1-r2), 1.62) * lerp(.68, 1, grano);
                    float a5 = saturate(cuerpo * i.color.a * 1.22);
                    return half4(i.color.rgb * lerp(.78, 1.12, grano) * a5, a5);
                }
                if (_Modo > 3.5)
                {
                    // Resplandor del fuego sobre el suelo: aditivo, late distinto en cada foco (fase en el canal rojo).
                    float ph = i.color.r * 40;
                    float tiempoFuego = _Reloj * .512;
                    float latido = .81 + .105*sin(tiempoFuego*2.2 + ph)
                        + .045*sin(tiempoFuego*5.4 + ph*2.3) + .027*sin(tiempoFuego*9.2 + ph*.7);
                    float r = length(p);
                    float halo = pow(saturate(1-r), 2.3);
                    float nucleo = pow(saturate(1-r*1.9), 2.0);
                    half3 calido = lerp(half3(1,.28,.045), half3(1,.65,.24), nucleo);
                    half3 espectral = lerp(half3(.045,.57,.69), half3(.28,.97,1), nucleo);
                    half3 tono = lerp(espectral, calido, i.color.g);
                    float fuerza = (halo*.74 + nucleo*.56) * i.color.a * latido * lerp(lerp(1.16, .31, _Dia), lerp(1, .52, _Dia), i.color.g);
                    return half4(tono * fuerza, 0);
                }
                float alfa;
                half3 color = i.color.rgb;
                if (_Modo < 1.5)
                {
                    float2 uv = i.uv * float2(4.2,3.1) + float2(-t*.15, -t*.11);
                    float n = ruido(uv) * .58 + ruido(uv*2.1+7.1)*.29 + ruido(uv*4.3-t*.025)*.13;
                    float borde = saturate(1-dot(p,p));
                    alfa = borde*borde * smoothstep(.17,.80,n) * i.color.a;
                    color *= lerp(.72,1.12,n);
                }
                else if (_Modo < 2.5)
                {
                    float radio = length(p);
                    float halo = pow(saturate(1-radio), 2.4);
                    float nucleo = exp2(-18 * dot(p,p));
                    float pulso = .85 + .15 * sin(_Reloj * 3.6 + i.color.g * 28);
                    half3 brillo = color * halo * .49 + lerp(color, half3(1,.69,.29), .30) * nucleo * .89;
                    return half4(brillo * i.color.a * pulso * lerp(1,.68,_Dia), 0);
                }
                else
                {
                    alfa = (1-smoothstep(.25,.9,abs(p.x)+abs(p.y))) * i.color.a;
                }
                alfa = saturate(alfa);
                return half4(color*alfa, alfa);
            }
            ENDCG
        }
    }
}
