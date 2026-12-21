Shader "Campania/Bosque Ardiente/Fondo"
{
    Properties
    {
        [HideInInspector] _SalidaBosque ("Salida del bosque", Vector) = (0,0,0,0)
        _Horizonte ("Valle distante", 2D) = "black" {}
        _Copas ("Siluetas", 2D) = "black" {}
        _Panorama ("Valle ilustrado",Float) = 0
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
            sampler2D _Nube, _Horizonte, _Copas;
            float _Panorama;
            float4 _ClimaBosque, _SalidaBosque;
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float4 pantalla:TEXCOORD1; float pie:TEXCOORD2; };

            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.pantalla=ComputeScreenPos(o.pos);
                float4 baseClip=ComputeScreenPos(mul(UNITY_MATRIX_VP,float4(unity_ObjectToWorld._m03,_BaseY,unity_ObjectToWorld._m23,1)));
                o.pie=baseClip.y/max(.01,baseClip.w);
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


            half bosqueLejano(float x,float y,float escala)
            {
                float id=floor(x);
                float r=hash(float2(id,8.2));
                float v=y/(escala*(.54+.46*r));
                float u=frac(x);
                float2 uv=r<.5 ? float2(.033+.43*u,.54+.357*saturate(v)) :
                    float2(.548+.377*(1-u),.530+.451*saturate(v));
                return tex2Dlod(_Copas,float4(uv,0,1.5)).a*step(0,v)*step(v,1);
            }

            half4 Valle(v2f i)
            {
                float2 uv=i.pantalla.xy/i.pantalla.w;
                float cam=_WorldSpaceCameraPos.x-unity_ObjectToWorld._m03;
                float ancho=_ScreenParams.x/_ScreenParams.y;
                float x=(uv.x-.5)*ancho;
                float h=uv.y-i.pie;
                float ventana=max(.098,1-i.pie);
                // Con poca pantalla libre se recorta el valle manteniendo las proporciones del cielo.
                float y=.54+(h-.62*ventana)*min(2.14,.69/ventana+.1);
                float t=_Reloj;
                // Las nubes, el bosque intermedio y la primera hilera se desplazan a distinta velocidad.
                float u=.54+x*min(.42,.84/ancho)+clamp(cam*.0039,-.16,.16);
                float2 valle=float2(1-abs(1-frac(u*.5)*2),clamp(y,.005,.994));
                half3 fondo=tex2D(_Horizonte,valle).rgb;
                float2 p=float2((x+cam*.023)*6.3-t*.045,y*3.7-t*.083);
                float vapor=ruido(p+ruido(p*1.6+7.3)*1.6)*.65+ruido(p*3.5)*.35;
                half fuego=smoothstep(.043,.34,fondo.r-fondo.b)*smoothstep(.18,.49,fondo.r);
                half pulso=.88+.09*sin(t*3.1+u*170)+.12*ruido(float2(u*235,t*2));
                half4 clima=_ClimaBosque;
                half3 tinte=lerp(half3(.25,.36,.55),half3(1.03,1.02,1),_Dia);
                tinte+=clima.x*.9*half3(.45,.075,-.12)+clima.w*half3(-.08,.14,.23);
                half3 color=fondo*tinte+half3(.57,.13,.013)*fuego*pulso*(1-.41*clima.y);
                float cresta=.093+.13*ruido(float2((x+cam*.019)*4,21.7));
                float alturaCerca=.112+h*(.63/ventana+.2);
                float d=alturaCerca-cresta;
                float lengua=ruido(float2((x+cam*.019)*173+d*3.1,d*27-t*1.83)+vapor*2.3);
                float jiron=ruido(p*4.3+vapor*3.1);
                half arde=smoothstep(.48,.71,ruido(float2((x+cam*.019)*11,5.2)));
                half lumbre=exp2(-abs(d-.023-.039*lengua)*49)*arde*(.29+.71*jiron)
                    *(1-smoothstep(.064,.135,d));
                // En la cresta estrecha evitar destellos de un solo píxel.
                half perfil = 1-smoothstep(.015,.065,fwidth(d));
                color+=half3(.36,.064,.008)*lumbre*(.42+lerp(.48,lengua*lengua*2.1,perfil))*pulso*(1-.38*clima.y);
                float tramo=(x+cam*.019)*26;
                half ramas=max(bosqueLejano(tramo,d,.145),bosqueLejano(tramo*1.28+.45,d+.013,.115));
                half sombra=max(ramas,1-smoothstep(-.015,.016,d));
                color=lerp(color,half3(.009,.009,.013)+lumbre*half3(.071,.012,.003),sombra*.93);
                half humo=smoothstep(.32,.78,vapor*.72+jiron*.28)*(1-smoothstep(.21,.73,y));
                humo=saturate(humo+arde*smoothstep(.12,.36,d)*(1-smoothstep(.29,.61,d))*.34*vapor);
                color=lerp(color,lerp(half3(.022,.026,.037),half3(.043,.036,.038),_Dia)+lumbre*half3(.19,.042,.004),humo*.62);
                color=lerp(color,half3(.081,.107,.128)*lerp(.48,1,_Dia),(.34*clima.y+.69*clima.z)*(.65+vapor*.39));
                color*=1-(1-_Dia)*.64*smoothstep(.48,.64,y)*smoothstep(.09,.33,fondo.r);
                return half4(color * .57, 1);
            }

            half4 frag(v2f i) : SV_Target
            {
                if (_Panorama>.5)
                {
                    half4 fondoActual = Valle(i);
                    float dx = i.world.x - _SalidaBosque.x;
                    if (_SalidaBosque.z<=0 || dx<=0) return fondoActual;
                    float h = i.world.y - _BaseY + 1.3;
                    float cresta = .24*ruido(float2(dx*.82,8.2))+.11*ruido(float2(dx*2.73,4.1))
                        + ruido(float2(dx*.095,_SalidaBosque.w))*1.5
                        + ruido(float2(dx*.31,1.3))*.71;
                    float nubes = ruido(float2(dx*.16-_Reloj*.026,h*.49));
                    half3 cieloClaro = lerp(half3(.33,.235,.142),half3(.087,.119,.138),
                        smoothstep(2,8,h+3*nubes));
                    half3 cumbre = lerp(half3(.014,.021,.017),half3(.072,.083,.086),
                        smoothstep(1.1,1.36,h-.72*cresta));
                    float colina = ruido(float2(dx*.154,9.19))+.21*ruido(float2(dx*.61,2.55));
                    float bruma = ruido(float2(dx*.24-_Reloj*.032,h*.65));
                    cumbre *= .67+.42*bruma+.15*ruido(float2(dx*1.07,h));
                    cumbre = lerp(half3(.013,.018,.014),cumbre,smoothstep(.58,1.53,h-colina));
                    half3 aire = lerp(cumbre,cieloClaro,smoothstep(2.15,2.25,h-cresta));
                    aire += half3(.048,.039,.025)*smoothstep(.39,.83,nubes)*smoothstep(.85,3.6,h);
                    aire = lerp(aire,half3(.12,.14,.155),.48*_ClimaBosque.y+.65*_ClimaBosque.z);
                    aire *= lerp(half3(.076,.16,.32),half3(1,1,1),_Dia);
                    return half4(lerp(fondoActual.rgb,aire,smoothstep(1,16,dx)),1);
                }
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
                // Los perfiles permanecen fijos mientras las nubes atraviesan el valle.
                float loma = ruido(float2(x*.095, 3.7)) * 2.7 + ruido(float2(x*.31,8)) * .91
                    + ruido(float2(x*1.14,4)) * .34 + ruido(float2(x*4.6,10)) * .13;
                float sierra = 3.45 + loma*.84 + ruido(float2(x*.042, 6)) * 2.5;
                float valle = 1.15 + loma*.42 + ruido(float2(x*.134, 24)) * 1.65
                    + ruido(float2(xLocal*7.2,13)) * .29;
                half3 humoOriginal = color;
                half3 cielo = lerp(half3(.013,.021,.027),half3(.108,.172,.183),_Dia);
                float claro = saturate(.88 - densidad*.64 + (fondo-.5)*.6);
                color = lerp(color, cielo * claro + luz*.66, .83);
                float ocaso = exp2(-abs(altura-sierra)*.58);
                color += half3(.16,.047,.012)*ocaso*claro;
                half3 montana = cielo*(.16 + frente*.34) + half3(.011,.009,.009) + luz*.42;
                color = lerp(color, montana, 1-smoothstep(sierra-.07,sierra+.07,altura));
                float columna = ruido(float2(xLocal*.58 - .32*altura + giro.x*.9, 15.7));
                float mancha = smoothstep(.26,.7,columna);
                float lejanos = smoothstep(.35,.76, ruido(float2(xLocal*.23,7.6))*.68 + columna*.32);
                float incendio = exp2(-abs(altura-valle)*1.04) * (.31+.69*focos) * respira * (.10+.90*mancha) * lejanos;
                color += half3(.47,.092,.009) * incendio * (1.24-densidad);
                color = lerp(color, cielo*.095 + half3(.008,.005,.005) + luz*.32,
                    1-smoothstep(valle-.05,valle+.05,altura));
                float brasa = ruido(float2(xLocal*9.3,altura*3.5-_Reloj*.35));
                float lenguas = exp2(-abs(altura-valle-.09)*11) * smoothstep(.33,.85,brasa);
                float vapor = ruido(float2(xLocal*.25-deriva*.043, altura*.96-tiempoHumo*.057)+giro);
                float velo = saturate(.14 + .64*smoothstep(.28,.79,vapor*.53+frente*.47));
                color = lerp(color, humoOriginal + cielo*.26, velo);
                color += cielo*.21 * vapor * (1-smoothstep(1,6,altura));
                float humoAlto = smoothstep(.58,.93,columna + (vapor-.5)*.48)
                    * smoothstep(.15,1.1,altura-valle) * (1-smoothstep(2,6,altura-valle));
                color = lerp(color, humoOriginal*.38 + cielo*.065, humoAlto*.72);
                color += half3(1,.19,.017) * incendio * lenguas * .85;
                float pie = 1-smoothstep(.2,2.65,altura);
                float remolinos = ruido(float2(xLocal*.83-deriva*.11,altura*.77-tiempoHumo*.22)+giro);
                float claridad = smoothstep(.27,.75,remolinos*.39+vapor*.29+frente*.32);
                color += half3(.18,.036,.008)*pie*claridad*focos;
                color *= .79 + .28*remolinos;
                return half4(color * .57, 1);
            }
            ENDCG
        }
    }
}
