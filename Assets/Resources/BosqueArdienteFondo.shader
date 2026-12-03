Shader "Campania/Bosque Ardiente/Fondo"
{
    Properties
    {
        _Reloj ("Tiempo", Float) = 0
        _Deriva ("Viento horizontal", Float) = 1
        _Dia ("Luz diurna", Range(0,1)) = 1
        _BaseY ("Altura del suelo junto a la pared", Float) = 27
        _Nube ("Flipbook de masas de humo 8x8", 2D) = "black" {}
        _UsarNube ("Usar masas de humo", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Geometry+20" "RenderType"="Opaque" }
        Cull Off
        ZWrite On
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            float _Reloj, _Dia, _BaseY, _Deriva, _UsarNube;
            sampler2D _Nube;
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; };

            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            float hash(float2 p)
            {
                float3 q = frac(p.xyx * .1031);
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            float ruido(float2 p)
            {
                float2 celda = floor(p), f = frac(p);
                f = f * f * (3 - 2*f);
                return lerp(lerp(hash(celda), hash(celda+float2(1,0)), f.x),
                    lerp(hash(celda+float2(0,1)), hash(celda+1), f.x), f.y);
            }

            half4 CuadroNube(float indice, float2 uv)
            {
                float n = fmod(indice, 64);
                float fila = floor(n / 8);
                float columna = n - fila * 8;
                return tex2Dlod(_Nube, float4((columna + uv.x) / 8, 1 - (fila + 1 - uv.y) / 8, 0, 0));
            }

            // Una hilera de masas que suben muy despacio mientras derivan con el viento.
            // Se dibujan sobre el color de la pared: oscurecen el cuerpo y reciben luz cálida por debajo.
            half3 Masas(half3 color, half3 brillo, float x, float altura, float ancho, float velocidad, float semilla)
            {
                float u = (x - _Reloj * _Deriva * velocidad) / ancho + semilla;
                float primera = floor(u - .5);
                for (int k = 0; k < 2; k++)
                {
                    float id = primera + k;
                    float a = hash(float2(id, semilla)), b = hash(float2(id, semilla + 7.3));
                    float fase = frac(_Reloj * lerp(.017, .027, b) + a);
                    float lado = ancho * lerp(1.05, 1.45, b) * lerp(.82, 1.18, fase);
                    float2 centro = float2((id + .5 + (a - .5) * .34 - u) * ancho, lerp(1.0, 12.5, fase) + (b - .5) * 2.4);
                    // Más anchas que altas: bancos de humo, no bolas.
                    float2 uv = float2(-centro.x / 1.30, (altura - centro.y) / .90) / lado + .5;
                    // Dos octavas deforman el contorno y evitan que se lea como un círculo.
                    float2 q = float2(x - _Reloj * _Deriva * velocidad, altura - _Reloj * .22) * .34 + semilla;
                    uv += (float2(ruido(q), ruido(q + 9.1)) - .5) * .23
                        + (float2(ruido(q * 2.7 + 3.4), ruido(q * 2.7 + 15.8)) - .5) * .095;
                    if (any(uv < .01) || any(uv > .99)) continue;
                    float2 borde = uv * 2 - 1;
                    // Volteado en vertical: el relieve iluminado de la textura queda mirando al incendio.
                    float2 uvTextura = float2(a > .5 ? 1 - uv.x : uv.x, 1 - uv.y);
                    float n = a * 64 + _Reloj * 1.6;
                    half4 muestra = lerp(CuadroNube(floor(n), uvTextura), CuadroNube(floor(n) + 1, uvTextura), frac(n));
                    // El relieve está pintado en la textura: se lee en gamma para que no se aplaste en proyectos lineales.
                    half3 pintado = muestra.rgb;
                    #ifndef UNITY_COLORSPACE_GAMMA
                    pintado = LinearToGammaSpace(pintado);
                    #endif
                    half relieve = saturate((dot(pintado, half3(.33,.34,.33)) - .26) * 3.2);
                    float presencia = smoothstep(0, .24, fase) * (1 - smoothstep(.62, 1, fase));
                    float forma = muestra.a * (1 - smoothstep(.30, 1.0, length(borde)));
                    float erosion = ruido(q * 1.9 + 21.3) * .62 + ruido(q * 4.3 + 5.5) * .38;
                    float densidad = smoothstep(.06, .78, forma - (1 - erosion) * .34) * presencia;
                    half bajo = saturate(.60 - borde.y * .85);
                    half3 masa = half3(.0042,.0034,.0038) * lerp(.55, 1.8, relieve)
                        + brillo * bajo * (relieve * relieve * 1.05 + (1 - densidad) * .42);
                    color = lerp(color, masa, saturate(densidad * .88));
                }
                return color;
            }

            half4 frag(v2f i) : SV_Target
            {
                float x = i.world.x;
                float xLocal = x - unity_ObjectToWorld._m03;
                float altura = max(0, i.world.y - _BaseY);
                float tiempoHumo = _Reloj * 1.18;
                float deriva = tiempoHumo * _Deriva;
                float2 p = float2(x * .081 + xLocal * .037 - deriva * .038, altura * .184 - tiempoHumo * .026);
                float2 giro = float2(ruido(p * .62 + 8.5), ruido(p * .68 + 19.4)) - .5;
                float frente = ruido(p + giro * 2.44) * .47
                    + ruido(p * 2.31 + giro * 1.32 + 4.1) * .33
                    + ruido(p * 4.82 + giro * .74 + 11.2) * .15
                    + ruido(p * 8.17 + 7.2) * .05;
                float fondo = ruido(float2(x * .056 + xLocal * .013 - deriva * .016, altura * .16 - tiempoHumo * .019) + 31.8);
                float densidad = smoothstep(.30, .69, frente);
                half3 humo = lerp(half3(.0026,.0025,.0031), half3(.013,.011,.012), fondo*.43 + densidad*.57);
                humo *= lerp(.88, .66, densidad) * lerp(.77, 1, _Dia);

                // Focos difusos detrás de las volutas, con alturas irregulares y una respiración lenta.
                float incendios = ruido(float2(x * .048 + xLocal * .012 - deriva * .009, 18.3)) * .72
                    + ruido(float2(x * .098 + xLocal * .024 - deriva * .014, 9.7)) * .28;
                float focos = smoothstep(.20, .70, incendios);
                float alturaLuz = 2.4 + 4.7 * incendios + 1.7 * fondo;
                float resplandor = exp2(-max(0, altura - 1.8) / alturaLuz)
                    * (1 - smoothstep(4.5 + 4 * fondo, 15.5 + 3 * frente, altura));
                float respira = .90 + .065 * sin(tiempoHumo * .30 + x * .099)
                    + .035 * sin(tiempoHumo * .49 - x * .173);
                float transmision = lerp(.075, .97, pow(1-densidad, 1.43));
                half3 naranja = lerp(half3(.49,.068,.006), half3(.94,.245,.027), focos * (.33 + .67 * fondo));
                half3 luz = naranja * resplandor * lerp(.09,1,focos) * respira * transmision
                    * lerp(.78, .67, _Dia);
                luz *= 1 + .21 * (1 - smoothstep(1.0, 8.0, altura));
                half3 color = humo + luz * .90;
                if (_UsarNube > .5)
                {
                    half3 brillo = naranja * lerp(.25,1,focos) * respira * exp2(-max(0, altura - 2) / 7.5) * .72;
                    color = Masas(color, brillo, x, altura, 13.5, .13, 3.1);
                    color = Masas(color, brillo, x, altura - 1.6, 8.6, .21, 17.7);
                }
                return half4(color, 1);
            }
            ENDCG
        }
    }
}
