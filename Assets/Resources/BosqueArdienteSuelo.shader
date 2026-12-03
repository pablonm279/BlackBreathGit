Shader "Campania/Bosque Ardiente/Suelo"
{
    Properties
    {
        _MainTex ("Textura de suelo del inspector", 2D) = "white" {}
        _SueloQuemado ("Albedo de ceniza, corteza y carbón", 2D) = "gray" {}
        _BumpMap ("Relieve de ceniza y corteza", 2D) = "bump" {}
        _Color ("Tinte de textura del inspector", Color) = (1,1,1,1)
        _UsarTextura ("Conservar textura procedural del inspector", Range(0,1)) = 0
        [HideInInspector] _GrietaBosque ("Grieta espectral", Vector) = (0,0,0,0)
        _OrigenTerreno ("Origen compartido del terreno", Vector) = (0,0,0,0)
        [HideInInspector] _LimiteHumoZ ("Corte visual tras el humo", Float) = 100000
        _Reloj ("Tiempo de campaña", Float) = 0
        _Dia ("Luz diurna", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200
        CGPROGRAM
        #pragma surface surf Mate fullforwardshadows addshadow
        #pragma target 3.0
        sampler2D _MainTex, _SueloQuemado, _BumpMap;
        half4 _Color;
        half _UsarTextura, _Dia;
        float4 _OrigenTerreno, _GrietaBosque;
        float _Reloj;
        float _LimiteHumoZ;
        struct Input { float2 uv_MainTex; float3 worldPos; };

        half4 LightingMate(SurfaceOutput superficie, UnityGI gi)
        {
            half3 luz = gi.light.color;
            half incidencia = saturate(dot(superficie.Normal, gi.light.dir));
            #if defined(USING_DIRECTIONAL_LIGHT) || defined(DIRECTIONAL) || defined(DIRECTIONAL_COOKIE)
                // Compresión suave de las luces direccionales. Las luces puntuales del fuego mantienen su alcance.
                half pico = max(luz.r, max(luz.g, luz.b));
                luz *= .88 / (1 + .140 * max(0, pico - 1));
                incidencia = lerp(.055, .91, incidencia);
            #elif defined(POINT) || defined(POINT_COOKIE)
                // Compensa el albedo del carbón en los focos puntuales cálidos y espectrales.
                luz *= 3.35;
            #endif
            half3 difusa = luz * incidencia;
            #ifdef UNITY_LIGHT_FUNCTION_APPLY_INDIRECT
                difusa += gi.indirect.diffuse * .91;
            #endif
            return half4(superficie.Albedo * difusa, superficie.Alpha);
        }

        void LightingMate_GI(SurfaceOutput superficie, UnityGIInput data, inout UnityGI gi)
        {
            LightingLambert_GI(superficie, data, gi);
        }

        float Valor(float2 celda)
        {
            float3 p = frac(float3(celda.xyx) * .1031);
            p += dot(p, p.yzx + 33.33);
            return frac((p.x + p.y) * p.z);
        }

        float Ruido(float2 p)
        {
            float2 celda = floor(p);
            float2 f = frac(p);
            f = f*f*(3-2*f);
            return lerp(lerp(Valor(celda), Valor(celda+float2(1,0)), f.x),
                lerp(Valor(celda+float2(0,1)), Valor(celda+1), f.x), f.y);
        }

        void surf(Input i, inout SurfaceOutput o)
        {
            // El corte también se usa al generar la textura de profundidad de la niebla.
            clip(_LimiteHumoZ - i.worldPos.z);
            float2 p = i.worldPos.xz - _OrigenTerreno.xz;
            float2 rotado = mul(float2x2(.76,-.65,.65,.76), p);
            float2 uvRoca = p * .27;
            float2 uvCeniza = rotado * .53 + float2(.37, .71);
            half3 piedra = tex2D(_SueloQuemado, uvRoca).rgb;
            half3 ceniza = tex2D(_SueloQuemado, uvCeniza).rgb;

            // El polvo se deposita en lo plano. El albedo rompe sus bordes a escala de piedras y astillas.
            float3 pendiente = cross(ddx(i.worldPos), ddy(i.worldPos));
            float plano = abs(pendiente.y) * rsqrt(max(dot(pendiente, pendiente), 1e-12));
            float banco = Ruido(p * .22) * .53 + Ruido(rotado * .59 + 8.6) * .47;
            float veta = Ruido(rotado * float2(.36, 1.3) + 19.2);
            half valor = dot(ceniza, half3(.22, .70, .08));
            half deposito = smoothstep(.27,.74,banco*.65 + veta*.19 + saturate(valor*3.f)*.16)
                * lerp(.57,1,smoothstep(.77,.985,plano));
            half3 tierra = piedra * half3(.81,.75,.69);
            half3 mineral = lerp(ceniza, valor.xxx, .62) * half3(.89,.98,1.09);
            half3 albedo = lerp(tierra, mineral, deposito);
            // El sol de campaña usa una intensidad alta. Mantén la ceniza mate y el carbón oscuro.
            half estrato = smoothstep(.22,.72,banco*.70 + veta*.30);
            half intensidadTextura = dot(albedo, half3(.22,.70,.08));
            albedo *= (.169 / (1 + 1.55 * intensidadTextura)) * lerp(.57,1.12,estrato)
                * lerp(.86,1.07,Ruido(p*.13+4.7));
            albedo = lerp(albedo, tex2D(_MainTex, i.uv_MainTex).rgb * _Color.rgb, _UsarTextura);

            // Orientaciones no coincidentes y mipmaps conservan el grano sin mostrar el mosaico.
            half2 relieveRoca = UnpackNormal(tex2D(_BumpMap, uvRoca * .59)).xy;
            half2 relieveCeniza = UnpackNormal(tex2D(_BumpMap, uvCeniza * .71)).xy;
            relieveCeniza = mul(float2x2(.76,.65,-.65,.76), relieveCeniza);
            half2 relieve = lerp(relieveRoca, relieveCeniza, deposito) * .22;
            o.Normal = normalize(half3(relieve,1));
            o.Albedo = albedo * lerp(half3(.92,.96,1.035), half3(1.025,.990,.965), _Dia)
                * lerp(.956,1.492,_Dia);
            o.Specular = 0;
            o.Gloss = 0;
            o.Emission = o.Albedo * lerp(.083,.015,_Dia);
            float2 corte = i.worldPos.xz - _GrietaBosque.xy;
            if (_GrietaBosque.w > .5 && abs(corte.x) < _GrietaBosque.z && abs(corte.y) < 2.3)
            {
                float x = corte.x;
                float eje = .48*sin(x*.83) + .28*sin(x*2.1 + .6) + (Ruido(float2(x*3.2,11))-.5)*.59;
                float punta = 1-smoothstep(.65,1,abs(x)/_GrietaBosque.z);
                float ancho = (.16 + .38 * Ruido(float2(x*1.13,7.2))) * punta;
                float distancia = abs(corte.y-eje);
                float rama = abs(corte.y-eje-.42*(x+1.5));
                float extremoRama = smoothstep(-1.5,-.85,x)*(1-smoothstep(.35,1.3,x));
                float hendidura = max(1-smoothstep(ancho*.58,ancho+.07,distancia),
                    (1-smoothstep(.035,.17,rama))*extremoRama);
                float ramaCorta = abs(corte.y-eje+.54*(x-1.7));
                hendidura = max(hendidura, (1-smoothstep(.05,.16,ramaCorta))
                    * smoothstep(1.65,1.94,x)*(1-smoothstep(2.7,3.6,x)));
                float reborde = (1-smoothstep(ancho,ancho+.66,distancia)) * punta;
                float vetaFria = (1-smoothstep(.025,.17,abs(corte.y-eje-.04)))
                    * smoothstep(.27,.80,Ruido(float2(x*2.32-_Reloj*.085,5.4))) * punta;
                o.Albedo *= lerp(1,.40,reborde) * lerp(1,.14,hendidura*punta);
                o.Emission += half3(.021,.128,.169)*vetaFria*lerp(.56,.17,_Dia);
            }
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
