Shader "Campania/Bosque Ardiente/Suelo"
{
    Properties
    {
        [HideInInspector] _ContactoBosque ("Contacto", 2D) = "black" {}
        [HideInInspector] _MapaCalor ("Luz indirecta del fuego", 2D) = "black" {}
        _MainTex ("Textura de suelo del inspector", 2D) = "white" {}
        _SueloQuemado ("Albedo de ceniza, corteza y carbón", 2D) = "gray" {}
        _BumpMap ("Relieve de ceniza y corteza", 2D) = "bump" {}
        _Color ("Tinte de textura del inspector", Color) = (1,1,1,1)
        _UsarTextura ("Conservar textura procedural del inspector", Range(0,1)) = 0
        [HideInInspector] _FisuraBosque ("Pizarra", 2D) = "black" {}
        [HideInInspector] _UsarFisura ("Pizarra disponible", Float) = 0
        [HideInInspector] _GrietaBosque ("Grieta espectral", Vector) = (0,0,0,0)
        [HideInInspector] _SalidaBosque ("Salida del bosque", Vector) = (0,0,0,0)
        _OrigenTerreno ("Origen compartido del terreno", Vector) = (0,0,0,0)
        [HideInInspector] _LimiteHumoZ ("Corte visual tras el humo", Float) = 100000
        [HideInInspector] _PerfilCorteBosque ("Perfil de la pared en la izquierda", Vector) = (0,1,0,0)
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
        float4 _AreaContactoBosque, _AreaCalor, _ClimaBosque;
        float _SolBosque;
        sampler2D _MapaCalor;
        sampler2D _ContactoBosque;
        sampler2D _MainTex, _SueloQuemado, _BumpMap;
        half4 _Color;
        half _UsarTextura, _Dia;
        sampler2D _FisuraBosque;
        half _UsarFisura;
        float4 _SalidaBosque, _OrigenTerreno, _GrietaBosque;
        float _Reloj;
        float _LimiteHumoZ;
        float4 _PerfilCorteBosque;
        // Focos de incendio que crecen (FocosIncendioBosque): xy centro XZ, z radio inicial, w semilla del contorno.
        float4 _FocosQuemados[32];
        // x crecimiento, yz dirección XZ del lado que no crece, w elongación (1 circular).
        float4 _FocosCrecimiento[32];
        // xy dirección XZ del lado que crece un 5% más, zw eje largo (cos, sin).
        float4 _FocosForma[32];
        float _CantidadFocosQuemados;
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
            float retrocesoIzquierdo = 1 - smoothstep(0, _PerfilCorteBosque.y, i.worldPos.x - _PerfilCorteBosque.x);
            clip(_LimiteHumoZ + retrocesoIzquierdo * _PerfilCorteBosque.z - i.worldPos.z);
            float2 p = i.worldPos.xz - _OrigenTerreno.xz;
            float2 rotado = mul(float2x2(.76,-.65,.65,.76), p);
            // Bancos de ceniza a sotavento. La escala mayor rompe las repeticiones de la textura.
            float banco = Ruido(p * .145 + 4.7);
            float2 viento = float2(p.x*.94 + p.y*.34, p.y*.94 - p.x*.34);
            float bolsas = Ruido(p*.63);
            viento.y += banco * 1.65 + .52 * bolsas;
            float veta = Ruido(viento * float2(.46,1.06) + 19.2);
            float2 uvRoca = p * .195 + banco*.14;
            float2 uvCeniza = rotado * .47 + float2(.37, .71);
            half3 piedra = tex2D(_SueloQuemado, uvRoca).rgb;
            half3 ceniza = tex2D(_SueloQuemado, uvCeniza).rgb;
            half grano = saturate(dot(ceniza,half3(.22,.70,.08))*3);
            half mineral = saturate(dot(piedra,half3(.22,.70,.08))*3);
            
            
            // Romper las vetas paralelas con el grano de la misma capa de ceniza.
            float arrastre = Ruido(viento*float2(1.43,4.25) + 7.1 + .43*veta);
            half deposito = smoothstep(.34,.76,banco*.27+veta*.18+arrastre*.12+grano*.17+bolsas*.26)
                * .82;
            half3 escoria = lerp(half3(.0052,.0055,.0064),half3(.031,.026,.024),mineral);
            half3 polvo = lerp(half3(.014,.017,.018),half3(.052,.058,.064),grano);
            half3 albedo = lerp(escoria,polvo,deposito);
            // Estrías cortadas en la pizarra y un filo de polvo en el lado alto.
            float falla = veta + .37*(arrastre-.5) + .09*(mineral-.5) - .46;
            float filtro = clamp(fwidth(falla),.012,.22);
            half fisura = 1-smoothstep(.006,.023+filtro,abs(falla));
            half filo = 1-smoothstep(.004,.015+filtro,abs(falla-.044));
            half expuesto = (1-deposito)*saturate(1-filtro*4);
            albedo *= (1 + expuesto*(filo*.41-fisura*.45)) * lerp(.82,1.10,arrastre) * lerp(.79,1.22,mineral);
            albedo = lerp(albedo, tex2D(_MainTex, i.uv_MainTex).rgb * _Color.rgb, _UsarTextura);
            half2 relieveRoca = UnpackNormal(tex2D(_BumpMap, uvRoca)).xy;
            half2 relieveCeniza = UnpackNormal(tex2D(_BumpMap, uvCeniza)).xy;
            relieveCeniza = mul(float2x2(.76,.65,-.65,.76), relieveCeniza);
            half2 relieve = lerp(relieveRoca*.48, relieveCeniza*.19, deposito);
            o.Normal = normalize(half3(relieve,1));
            o.Albedo = albedo * lerp(half3(.92,.96,1.035), half3(1.025,.990,.965), _Dia)
                * lerp(.956,1.492,_Dia);
            float2 uvContacto = (i.worldPos.xz - _AreaContactoBosque.xy)*_AreaContactoBosque.zw;
            // El borde húmedo comparte orientación con las copas. Se desvanece antes de la grieta.
            half musgo = 1-smoothstep(.13,.76,uvContacto.x*2.15 + (uvContacto.y-.61)*1.45
                + (banco-.5)*.55 + (bolsas-.5)*.33);
            musgo *= smoothstep(.42,.63,uvContacto.y) * step(.001,_AreaContactoBosque.z);
            o.Albedo *= lerp(half3(.86,.93,1.02),half3(.79,.90,.87),musgo);
            half contacto = tex2D(_ContactoBosque, (uvContacto+float2(.125,.05))/float2(1.15,1.10)).r;
            o.Albedo *= 1 - .81 * contacto;
            // Sombras frías entre bancos de ceniza, conservando el filo de la roca.
            half hollin = smoothstep(.28,.74,bolsas*.52+banco*.34+arrastre*.14);
            o.Albedo *= lerp(half3(.404,.451,.505), half3(.666,.691,.73), hollin)
                + .12 * filo * expuesto;
            o.Specular = 0;
            o.Gloss = 0;
            // La ceniza recoge luz fría entre los troncos. Se conserva el carbón oscuro y el contacto.
            half cenizaExpuesta = saturate(deposito*.78 + filo*expuesto*.45);
            half luzSuelo = 1 - .73 * contacto;
            // El relieve, las rutas y los radios de incendio no cambian con esta iluminación.
            half4 clima=_ClimaBosque;
            half claro=smoothstep(.30,.73,banco*.56+bolsas*.26+veta*.18);
            o.Albedo*=1+_SolBosque*_Dia*(claro*.39-.11)*half3(1,.85,.59);
            o.Albedo*=1+clima.x*.9*half3(.61,.075,-.30)+clima.y*half3(-.44,-.31,-.12)
                +clima.z*half3(-.18,-.07,.03)+clima.w*half3(-.30,.12,.23);
            o.Emission = o.Albedo * (lerp(.161,.024,_Dia)
                + half3(.092,.139,.182)*(.42 + cenizaExpuesta)*lerp(.66,1,_Dia));
            o.Emission+=luzSuelo*clima.x*half3(.077,.016,.002)*fisura*mineral*(.38+.62*expuesto)*(.62+.38*sin(_Reloj*1.25+p.x+veta*5));
            o.Emission+=luzSuelo*clima.w*half3(.002,.029,.033)*claro*(.12+.88*grano)*(.64+.36*sin(_Reloj*.74+p.y*.89+banco*8));
            [branch] if(clima.y>.005)
            {
                float2 c=rotado*1.83;
                float azar=Ruido(floor(c)*2.17);
                float edad=frac(_Reloj*(1.28+.54*frac(azar*31))+azar*13);
                float2 gota=frac(c)-.5+.32*float2(azar-.5,frac(azar*7)-.5);
                // Filtrar la circunferencia según su tamaño en pantalla, con las coordenadas continuas de la celda.
                float huella=max(fwidth(c.x),fwidth(c.y));
                half onda=(1-smoothstep(.014,.067+.42*huella,abs(length(gota)-edad*(.225+.096*frac(azar*19)))))
                    * (.067/(.067+.42*huella)) * (1-smoothstep(.085,.26,huella));
                half charco=smoothstep(.37,.68,bolsas*.55+veta*.45);
                o.Emission+=luzSuelo*half3(.046,.071,.094)*clima.y*charco*
                    (.14+onda*(1-edad)*smoothstep(.29,.55,azar)+.14*filo*expuesto)*lerp(.48,1,_Dia);
            }
            // Solo en la extensión de las crestas, lejos de los nodos.
            float profundidad = i.worldPos.z - (_LimiteHumoZ - 3.4);
            half bosque = retrocesoIzquierdo * smoothstep(-1.8, 1.6, profundidad);
            half sombra = smoothstep(.23,.69,banco*.7 + veta*.3);
            o.Albedo *= lerp(half3(1,1,1), half3(.32,.41,.43) * (.58 + sombra), bosque);
            half valle = smoothstep(.66,.88,uvContacto.y)*(1-smoothstep(.88,1.04,uvContacto.y));
            half neblina = valle * retrocesoIzquierdo * smoothstep(.28,.76,banco*.5+veta*.35+arrastre*.15);
            o.Emission += half3(.014,.024,.027)*neblina*lerp(.23,1,_Dia);
            half bruma = smoothstep(1.3, 10, profundidad + 2*banco);
            o.Emission += half3(.022,.029,.031) * bosque * bruma * lerp(.23,1,_Dia);
            // Luz rasante en las cenizas y brasas pequeñas en las fisuras.
            float2 uvCalor=(i.worldPos.xz-_AreaCalor.xy)*_AreaCalor.zw;
            half calor=tex2D(_MapaCalor,uvCalor).r;
            [branch] if (calor>.003)
            {
                half pulso=.89+.11*sin(_Reloj*1.76+p.x*1.31+p.y*.75);
                half rugosidad=.34+.66*mineral+.28*arrastre;
                half residuo=calor*smoothstep(.49,.88,calor);
                half chispa=smoothstep(.73,.94,Ruido(rotado*float2(17.6,23.8)+float2(grano*1.3,mineral*.84)+5.11))*smoothstep(.21,.67,mineral);
                half luz=calor*lerp(.96,.57,_Dia)*pulso;
                o.Albedo*=1-.50*residuo;
                o.Emission+=half3(.136,.030,.004)*rugosidad*luz
                    +half3(.79,.145,.013)*chispa*residuo*(.25+fisura)*pulso;
            }
            float2 corte = i.worldPos.xz - _GrietaBosque.xy;
            float2 uvPizarra = .5+corte/float2(max(1,2*_GrietaBosque.z),4.6);
            float2 dxRoca=ddx(uvPizarra), dyRoca=ddy(uvPizarra);
            [branch] if (_UsarFisura > .5 && all(abs(uvPizarra-.5)<.5))
            {
                half4 roca=tex2Dgrad(_FisuraBosque,uvPizarra,dxRoca,dyRoca);
                half fuerza=saturate((roca.g+.5*roca.b-1.5*roca.r)*16);
                half latido=.77+.23*sin(_Reloj*1.24+corte.x*2.1);
                o.Albedo=lerp(o.Albedo,roca.rgb*.16,roca.a);
                o.Emission+=half3(.026,.31,.37)*fuerza*roca.a*latido*lerp(1,.52,_Dia);
            }
            else if (_UsarFisura < .5 && _GrietaBosque.w > .5 && abs(corte.x) < _GrietaBosque.z && abs(corte.y) < 2.3)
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
                half aura = reborde*(.45+.55*grano)*(.8+.2*sin(_Reloj*.87+x*1.7));
                o.Emission+=half3(.003,.040,.049)*aura*lerp(.88,.39,_Dia);
            }
            // Tierra más quemada dentro de cada foco, con brasas que laten cerca del borde.
            // Pradera en los mismos metros de mundo de ambas mallas. Los incendios
            // de campaña se aplican después y siguen quemando también el pasto.
            float2 campo = i.worldPos.xz - _SalidaBosque.xy;
            [branch] if (_SalidaBosque.z > 0 && campo.x > 0)
            {
                float margen = campo.x - 1.35*sin(campo.y*.51+_SalidaBosque.w)
                    + (bolsas-.5)*2.1 + (veta-.5)*1.2;
                float prado = smoothstep(1.4,9.4,margen) * smoothstep(0,2,campo.x);
                float manojos = Ruido(viento*float2(1.9,4.7)+bolsas*2);
                float hebras = Ruido(viento*float2(12,28)+manojos);
                float oro = smoothstep(.43,.8,veta*.37+manojos*.32+banco*.31);
                half3 hojas = lerp(half3(.020,.029,.015),half3(.054,.050,.024),oro);
                float racha = Ruido(campo*float2(.17,.34)+float2(_Reloj*.086,0));
                hojas *= (.66+.30*hebras+.23*manojos+.27*grano)*(.86+.34*racha);
                hojas *= lerp(half3(.47,.61,.84),half3(.95,1,.92),_Dia);
                hojas *= 1 - .32*clima.y;
                // Sol suave en los claros. Conserva el color nocturno y los días cubiertos.
                hojas *= luzSuelo * (1 + _Dia*(1-.65*clima.y)*(.19+.29*racha));
                o.Albedo = lerp(o.Albedo,hojas,prado);
                o.Normal = normalize(lerp(o.Normal,half3(0,0,1),prado*.57));
                half3 ambientePrado = lerp(half3(.09,.15,.24),half3(.30,.265,.20),_Dia);
                o.Emission = lerp(o.Emission,hojas*ambientePrado,prado);
            }
            float quemado = 0, frente = 0, chamuscado = 0;
            // Borde con tres octavas (dentado fino). Se calcula solo en los píxeles cerca de algún foco.
            float temblor = -1;
            [branch] if (_CantidadFocosQuemados > 0)
            [loop] for (int k = 0; k < min(32, (int)_CantidadFocosQuemados); k++)
            {
                float4 foco = _FocosQuemados[k];
                float4 crecimiento = _FocosCrecimiento[k];
                float4 forma4 = _FocosForma[k];
                float2 delta = i.worldPos.xz - foco.xy;
                float distancia = length(delta);
                [branch] if (distancia < (foco.z + crecimiento.x * 1.05) * 1.25 * sqrt(max(1, crecimiento.w)) + .6)
                {
                    float2 direccion = delta / max(distancia, 1e-4);
                    // Mismo contorno que FocosIncendioBosque.RadioBorde.
                    float forma = Ruido(direccion * 1.9 + float2(foco.w, foco.w * .61)) * .65
                        + Ruido(direccion * 4.3 + float2(foco.w * 1.7 + 3.1, foco.w * 1.04 + 3.1)) * .35;
                    float avance = 1 - smoothstep(0, .75, dot(direccion, crecimiento.yz));
                    avance *= 1 + .05 * smoothstep(0, .75, dot(direccion, forma4.xy));
                    // Mismo FactorForma: elipse de igual área sobre su eje.
                    float e = max(1, crecimiento.w);
                    float c = dot(direccion, forma4.zw);
                    float elipse = rsqrt(c * c / e + (1 - c * c) * e);
                    float borde = (foco.z + crecimiento.x * avance) * (.78 + .44 * forma) * elipse;
                    if (temblor < -.5)
                        temblor = (Ruido(i.worldPos.xz * 3.1) - .5) * .16 + (Ruido(i.worldPos.xz * 9.7 + 5.1) - .5) * .08
                            + (Ruido(i.worldPos.xz * 23.3 + 1.7) - .5) * .035;
                    float d = distancia + temblor;
                    quemado = max(quemado, 1 - smoothstep(borde - .10, borde + .03, d));
                    chamuscado = max(chamuscado, 1 - smoothstep(borde, borde + .38, d));
                    frente = max(frente, (1 - smoothstep(borde - .30, borde + .01, d)) * smoothstep(borde - .75, borde - .28, d));
                }
            }
            if (chamuscado > 0)
            {
                float cenizaQuemada = Ruido(i.worldPos.xz * 5.3 + 2.7) * .6 + Ruido(i.worldPos.xz * 14.1 + 8.3) * .4;
                // Vetas finas de carbón dentro del parche.
                float veta = 1 - smoothstep(.025, .085, abs(Ruido(i.worldPos.xz * 2.6 + 11.3) - .5));
                o.Albedo *= lerp(1, .84, chamuscado * (1 - quemado)); // tierra apenas chamuscada alrededor
                o.Albedo *= lerp(1, lerp(.28, .60, smoothstep(.40, .85, cenizaQuemada)) * lerp(1, .55, veta), quemado);
                float chispa = smoothstep(.58, .86, Ruido(i.worldPos.xz * 4.7 + float2(_Reloj * .07, 6.3)));
                float latido = .75 + .25 * sin(_Reloj * 2.3 + cenizaQuemada * 9);
                // El resplandor acompaña el contorno real, incluso al contraerse con la lluvia.
                o.Emission += half3(.24,.042,.004) * frente * (.36+.64*cenizaQuemada) * latido * lerp(1,.58,_Dia);
                o.Emission += half3(.85, .26, .04) * (frente * chispa * latido + quemado * chispa * .12) * lerp(.30, .10, _Dia);
            }
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
