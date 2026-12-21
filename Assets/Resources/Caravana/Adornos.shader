Shader "BlackBreath/Caravana" {
    Properties {
        _Visibilidad ("Visibilidad", Range(0,1)) = 1
        _Desgaste ("Desgaste", Range(0,1)) = 1
        _MainTex ("Textura", 2D) = "white" {}
        _Color ("Tinte", Color) = (1,1,1,1)
        _Cochero ("Paleta de cochero", Float) = 0
        _Pelaje ("Pelaje de caballo", Float) = 0
        _Convoy ("Acabado de viaje", Float) = 0
        _SpecColor ("Reflejo", Color) = (.52,.50,.47,1)
        _Piel ("Modelo con UV", Float) = 0
    }
    SubShader {
        Tags { "RenderType"="Opaque" }
        Cull Off
        CGPROGRAM
        #pragma target 3.0
        #pragma surface surf BlinnPhong addshadow vertex:vert finalcolor:AcabadoMate exclude_path:deferred
        sampler2D _MainTex;
        float4 _Color, _Altura;
        float _Visibilidad, _Desgaste;
        float _Piel, _Cochero, _Pelaje, _Convoy;
        struct Input {
            float4 color : COLOR;
            float4 screenPos;
            float2 uv_MainTex;
            float2 local;
            float altura;
            float cielo;
            float facing : VFACE;
        };
        void vert(inout appdata_full v, out Input o) {
            UNITY_INITIALIZE_OUTPUT(Input,o);
            o.local = v.vertex.zy + v.vertex.x*float2(.71,.52);
            o.cielo = saturate(.5 + .5 * UnityObjectToWorldNormal(v.normal).y);
            o.altura = dot(_Altura, mul(unity_ObjectToWorld, v.vertex));
        }
        float grano(float2 p) {
            float3 q = frac(float3(p.xyx)*float3(.1031,.1030,.0973));
            q += dot(q,q.yzx+33.33);
            return frac((q.x+q.y)*q.z);
        }
        float ruido(float2 p) {
            float2 i = floor(p), t = frac(p);
            t = t*t*(3-2*t);
            return lerp(lerp(grano(i),grano(i+float2(1,0)),t.x),
                        lerp(grano(i+float2(0,1)),grano(i+1),t.x),t.y);
        }
        void AcabadoMate(Input i, SurfaceOutput o, inout fixed4 color) {
            if (_Convoy > .5) {
                // El mapa suma direccionales y un relleno blanco que sigue al grupo.
                // Limitar esas luces sin quitar el color local de antorchas e incendios.
                half3 directa = max(color.rgb, 0);
                half plano = smoothstep(.24h,.85h,abs(2*i.cielo-1));
                half contraste = lerp(.64h,1.h,plano);
                #ifdef UNITY_PASS_FORWARDADD
                    half calida = saturate((_LightColor0.r - _LightColor0.b) / max(.01h, _LightColor0.r));
                    half puntual = _WorldSpaceLightPos0.w * calida;
                    directa *= lerp(.045h, .44h, puntual);
                    half pico = max(directa.r, max(directa.g, directa.b));
                    color.rgb = directa * lerp(contraste,1.h,puntual) / (1 + lerp(25.h, 8.h, puntual) * pico);
                #else
                    // Hay paños de doble cara. Evaluar la normal del lado visible.
                    half cielo = saturate(.5h + (i.cielo-.5h) * (i.facing > 0 ? 1 : -1));
                    half3 relleno = o.Albedo * half3(.17h,.205h,.265h) * lerp(.48h,1.35h,cielo);
                    directa = max(directa - o.Emission, 0) * half3(.21h,.265h,.365h);
                    // Comprimir la intensidad antes de que el sol borre la veta.
                    half pico = max(directa.r, max(directa.g, directa.b));
                    color.rgb = (directa / (1 + 2.65h * pico) + relleno) * contraste + o.Emission;
                #endif
                return;
            }
            #ifdef UNITY_PASS_FORWARDADD
                // La contribución de cada luz puntual cae con la distancia y queda acotada.
                half3 luz = max(color.rgb, 0) * .32h;
                half pico = max(luz.r, max(luz.g, luz.b));
                color.rgb = luz / (1 + 8 * pico);
            #else
                half3 luz = max(color.rgb - o.Emission, 0) * lerp(.72h, .94h, _Pelaje);
                // Conservar el tono de la capa en sombra, sin sumar luz a pleno sol.
                half3 ambiente = o.Albedo * half3(.12h, .132h, .156h);
                ambiente *= lerp(.42h, 1.h, _Pelaje) * lerp(.53h, 1.32h, i.cielo);
                luz = sqrt(luz*luz + ambiente*ambiente);
                half pico = max(luz.r, max(luz.g, luz.b));
                color.rgb = luz / (1 + 1.85h * pico) + o.Emission;
            #endif
        }
        void surf(Input i, inout SurfaceOutput o) {
            // Fundido por cobertura. Mantiene las piezas opacas y su orden de profundidad.
            if (_Visibilidad < 1) {
                float2 px = floor(i.screenPos.xy / max(.0001, i.screenPos.w) * _ScreenParams.xy);
                clip(_Visibilidad - .0001 - frac(52.982 * frac(dot(px, float2(.06711, .00584)))));
            }
            // Las manchas viajan con cada superficie. La cota sólo controla el barro bajo.
            float2 p = lerp(i.local,i.uv_MainTex*18,_Piel);
            float mancha = ruido(p*1.7)*.55 + ruido(p*6.8)*.30 + ruido(p*24)*.15;
            float veta = ruido(p*float2(14,2.3));
            float polvo = lerp(ruido(p*32), .5, saturate(length(fwidth(p))*12));
            float3 base = lerp(i.color.rgb, tex2D(_MainTex,i.uv_MainTex).rgb*_Color.rgb,_Piel);
            float emite = (1-_Piel)*(1-i.color.a);
            float sombra = smoothstep(.34,.71,mancha+.16*(veta-.5));
            float barro = 1-smoothstep(.13,1.18,i.altura+.85*(mancha-.5)+.52*(polvo-.5));
            base = lerp(base, dot(base,float3(.26,.63,.11)).xxx, .19*(1-emite));
            float3 gastado = base*(.43+.58*sombra+.23*(polvo-.5));
            gastado = lerp(gastado,float3(.069,.049,.033)*(.44+mancha),barro*.79);
            gastado += float3(.016,.013,.009)*smoothstep(.74,.91,polvo)*sombra;
            // CocheroPaleta tiene tres tonos de rostro en la tercera fila. El resto es indumentaria.
            if (_Cochero > .5 && abs(i.uv_MainTex.y-.625) < .12 && i.uv_MainTex.x < .75) {
                float3 tez = i.uv_MainTex.x < .25 ? float3(.81,.63,.53) :
                             i.uv_MainTex.x < .5 ? float3(.93,.78,.66) : float3(.65,.47,.40);
                #ifndef UNITY_COLORSPACE_GAMMA
                    tez = GammaToLinearSpace(tez);
                #endif
                gastado = tez;
            }
            // Suavizar el hollín sobre el pelo y mantener contrastados los arneses.
            half3 capa = max(base, half3(.022h, .018h, .016h)) * (.8 + .2*sombra);
            gastado = lerp(gastado, capa, _Pelaje * .68);
            o.Specular = lerp(.19, .115, _Pelaje);
            o.Gloss = lerp(.055, .085, _Pelaje) * (1 - emite) * (1 - .65*barro);
            o.Albedo = lerp(base, gastado, _Desgaste * (1-emite));
            if (_Convoy > .5 && emite < .5) {
                // El lino, las tablas y el hierro se distinguen por su pigmento y cota.
                float alto = smoothstep(2.2, 5.4, i.altura);
                float claro = smoothstep(.16,.39, base.g);
                float lino = claro * alto * (1-_Pelaje);
                float hierro = (1-_Piel) * (1-smoothstep(.007,.026,abs(base.r-base.b))) * (1-claro);
                float vetaLarga = ruido(p*float2(1.3,14) + mancha*.72);
                float fibra = lerp(vetaLarga,.5,saturate(length(fwidth(p))*4));
                float3 pigmento = lerp(gastado, base*(.54+.36*sombra+.13*fibra),.58*lino);
                pigmento *= lerp(float3(.74,.76,.81),float3(.79,.92,1.13),lino);
                float rojo = smoothstep(.05,.13,base.r-base.g*1.8) * (1-_Piel);
                pigmento.gb *= 1-.36*rojo;
                // Mantener legibles las tapas de barriles y arcones a escala de mapa.
                float tapa = smoothstep(2.5,3.8,i.altura) * abs(2*i.cielo-1) * (1-_Piel) * (1-claro);
                pigmento += tapa * float3(.037,.034,.031) * (.5+sombra);
                pigmento *= 1 + (fibra-.5)*lerp(.34,.12,lino);
                float bajo = lerp(.53,1,smoothstep(.22,3.65,i.altura));
                o.Albedo = pigmento * lerp(bajo,1,_Pelaje*.5);
                o.Specular = lerp(.13,.39,hierro);
                o.Gloss = lerp(.016,.19,hierro)*(1-.85*barro);
            }
            o.Normal = float3(0,0,i.facing > 0 ? 1 : -1);
            o.Emission = base * emite * .85;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
