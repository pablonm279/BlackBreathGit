Shader "Campania/CaminoRegional"
{
    Properties
    {
        [HideInInspector] _Decorativo ("Senda fuera del grafo", Float) = 0
        _Color ("Transicion", Color) = (1,1,1,1)
        _MainTex ("Suelo local", 2D) = "gray" {}
        _Costra ("Costra, restos y humus", 2D) = "gray" {}
        _Piedra ("Piedra trabajada", 2D) = "gray" {}
        _Tramo ("Zona, lectura, tipo, rama", Vector) = (1,3,0,0)
        _TroncoPiedra ("Tramo compartido empedrado", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent-20" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            Offset -1,-1
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            sampler2D _MainTex, _Piedra, _Costra;
            float _Decorativo;
            float4 _Tramo, _Color, _CaminoVisionPantalla, _PasoPrecipitacion;
            half4 _ClimaSenderoBosque;
            half _NocheAldeaBosque;
            float _CaminoVisionActiva, _CaminoVisionDebug, _CaminoVisionSuavizado, _TroncoPiedra;
            float4 _PasoIluminacionCamino, _NedukazalIluminacionCamino;

            struct V {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 pantalla : TEXCOORD1;
                float2 mundo : TEXCOORD2;
                float2 rama : TEXCOORD3;
                float4 color : COLOR;
            };

            V vert(appdata_full v)
            {
                V o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.pantalla = ComputeScreenPos(o.pos);
                o.mundo = mul(unity_ObjectToWorld, v.vertex).xz;
                o.rama = v.texcoord1.xy;
                o.color = v.color;
                return o;
            }

            float hash2(float2 p)
            {
                float3 a = frac(p.xyx * float3(.1031,.103,.0973));
                a += dot(a,a.yzx+33.33);
                return frac((a.x+a.y)*a.z);
            }

            // Hiladas de ancho irregular sobre roca local. La antigüedad se
            // lee en bordes hundidos y losas faltantes, no en una grieta copiada.
            half3 Calzada(float2 uv, float grano, float2 mundo, out float hueco)
            {
                float lateral = abs(uv.y);
                float fila = step(0,uv.y);
                half3 veta = tex2D(_MainTex,mundo*.245).rgb;
                float deposito = tex2D(_Costra,mundo*.191+.133).g;
                float tramo = uv.x * 1.41 + fila*.41 + (deposito-.45)*.72;
                float2 id = float2(floor(tramo),fila);
                float azar = hash2(id+floor(mundo*.12)*57.7);
                float f = frac(tramo);
                float borde = (1-smoothstep(.022,.071+clamp(fwidth(tramo)*.5,.005,.06), min(f,1-f)))
                    * smoothstep(.30,.75,lateral);
                float erosion = smoothstep(.42,.83,azar)*smoothstep(.18,.82,deposito+.23);
                float deterioro = smoothstep(.71,.95,azar)*smoothstep(.32,.83,lateral)*(1-smoothstep(.28,.94,grano));
                hueco = 1-.76*deterioro;
                float2 losaUV = float2(uv.x*.213, .515+uv.y*.235);
                half3 losa = tex2D(_MainTex,losaUV).rgb;
                half3 piedra = lerp(losa,veta,.48+.22*erosion);
                piedra *= half3(1.43,1.38,1.33) * (.86 + .22*azar - .31*erosion - .33*borde);
                // Restos apagados del ribete de metal, sólo donde quedó la losa.
                float resabio = smoothstep(.71,.88,lateral)*(1-smoothstep(.84,.99,lateral))
                    * smoothstep(.68,.87,azar) * (1-erosion) * (1-smoothstep(.17,.54,f));
                piedra += half3(.053,.034,.018)*resabio;
                return lerp(piedra,veta,.34*deterioro);
            }

            half4 frag(V i) : SV_Target
            {
                float zona = _Tramo.x;
                float estado = _Tramo.y;
                bool pasado = estado > 4.5;
                bool elegido = estado > 3.5 && !pasado;
                bool posible = estado > 2.5 && !pasado;
                bool piedra = _Tramo.z > 1.5 || (_TroncoPiedra>.5 && i.rama.x < .08);
                bool dificil = _Tramo.z > .5 && _Tramo.z < 1.5;
                bool cascote = i.rama.y > .5;
                float2 d = (i.pantalla.xy/max(i.pantalla.w,.0001)-_CaminoVisionPantalla.xy)
                    / max(float2(.0001,.0001),_CaminoVisionPantalla.zw);
                float suave = clamp(_CaminoVisionSuavizado,.001,.45);
                float visto = 1-smoothstep(zona < 1.5 ? 1 : 1-suave,1+suave,length(d));
                float vision = lerp(1,max(visto,_CaminoVisionDebug),saturate(_CaminoVisionActiva));
                // Sólo el tramo físicamente recorrido queda legible fuera del alcance.
                // Las ramas no recorridas siguen recortadas por la máscara.
                if (pasado) vision = lerp(.86,1,vision);
                if (_Decorativo > .5) vision = 1;
                float unionY = _Tramo.w > .5 ? smoothstep(.02,.68,i.rama.x) : 1;
                clip(vision*unionY*i.color.a-.001);

                float borde = abs(i.uv.y);
                half3 local = tex2D(_MainTex,i.mundo*.245).rgb;
                half3 costra = tex2D(_Costra, i.mundo*.302 + .151).rgb;
                half lum = dot(local,half3(.25,.64,.11));
                half grano = saturate(zona < 1.5 ? (lum-.155)*5.8+.5 : zona < 2.5 ? lum*1.69 : lum*11.9);
                half irregular = tex2D(_Costra,i.mundo*.136 + .29).g;
                half mancha = saturate((costra.g+irregular)*3.85);
                float labio = borde + (grano-.43)*.218 + (mancha-.43)*.239;
                float aa = clamp(fwidth(i.uv.y)*.5,.016,.20);
                float rueda = abs(borde-.34+(grano-.5)*.067+(mancha-.5)*.044);
                float pisada = saturate(1.32-grano*.81-mancha*.52);
                float surco = (1-smoothstep(.031,.179+aa,rueda))*pisada;
                float orla = (1-smoothstep(.011,.062+aa,abs(rueda-.156)))*pisada;
                float orilla = smoothstep(.31,.79,labio);
                float apoyo = 1-smoothstep(piedra ? .72 : .48, .99, labio);
                float arte = 1;
                half3 color;
                if (zona > 2.5)
                {
                    color = Calzada(i.uv,grano,i.mundo,arte);
                    apoyo = 1-smoothstep(.76,.98,borde+(grano-.45)*.10+(mancha-.45)*.095);
                }
                else if (piedra)
                {
                    // Adoquín de tamaño constante aunque cambie el ancho del camino.
                    float2 uv = float2(i.uv.x*.28, i.uv.y*.203+.5);
                    half3 foto = tex2D(_Piedra,uv).rgb;
                    float luminancia = dot(foto,half3(.24,.67,.09));
                    float hendidura = 1-smoothstep(.03,.14,luminancia);
                    color = lerp(foto,luminancia.xxx,.58) * (zona < 1.5 ? half3(.98,.83,.67) : half3(.93,1.04,1.12));
                    color *= 1-.32*hendidura;
                    if (zona < 1.5) color = lerp(color,half3(.064,.052,.046),orilla*.45);
                    else color = lerp(color,local*.70,saturate(orilla*.74+hendidura*.25));
                    apoyo *= 1-orilla*hendidura*.43;
                }
                else if (zona < 1.5)
                {
                    // Ceniza compactada, dos rodadas y hombros de tierra quemada.
                    half3 ceniza = lerp(half3(.052,.044,.039),half3(.292,.222,.166),grano);
                    color = lerp(ceniza, costra*1.13, .19+.59*orilla);
                    color *= (1-.39*orilla)*(1-.62*surco+.17*orla);
                    color *= .86+.29*mancha;
                    apoyo *= lerp(.56,1,saturate(grano + .16 + surco - orilla*.31));
                }
                else
                {
                    // La nieve pisada toma el color del propio Paso; quedan
                    // grava y surcos mates, nunca un borde blanco continuo.
                    float nevada = saturate(_PasoPrecipitacion.y*.12 + _PasoPrecipitacion.w*.14);
                    float pasoOrilla = smoothstep(.30,.95,labio + (irregular-.43)*.18);
                    float grava = smoothstep(.28,.72,1-grano+mancha*.22);
                    half3 nieve = min(local,.64) * half3(.76,.80,.86);
                    half3 roca = lerp(half3(.10,.12,.15),costra*.63,grano*.66);
                    half3 compactada = lerp(nieve,roca,.16+grava*.29);
                    float tajo = 1-smoothstep(.04,.184+aa,rueda);
                    surco = max(surco,tajo*(posible ? .75 : .47));
                    color = lerp(compactada,roca,surco*(.82-.3*nevada));
                    color = lerp(color,local*.78,pasoOrilla*.73);
                    apoyo = 1-smoothstep(.40,.96,labio+(irregular-.48)*.21+(costra.g-.35)*.09);
                    apoyo *= .64+.24*surco+.10*(1-grava);
                }
                if (dificil) color *= .81+.22*grano;
                if (cascote)
                {
                    color = (zona < 1.5 ? half3(.115,.092,.069) : half3(.226,.285,.356)) * i.color.r;
                    apoyo = 1;
                }

                // La lectura de la decisión depende sobre todo de continuidad y
                // contraste local. No se ensancha la geometría al entrar el cursor.
                float peso = posible ? 1 : pasado ? .59 : estado > 1.5 ? .51 : .205;
                if (!posible)
                {
                    float erosion = saturate(.26+grano*.67+irregular);
                    peso *= pasado ? lerp(.80,1.10,surco) : lerp(.62,1,erosion);
                }
                if (zona >= 1.5)
                {
                    // Selección legible por contraste, sin sumar una luz que
                    // queme la calzada cuando cae el sol.
                    if (elegido) color *= half3(1.13,1.08,1.01);
                    float4 luz = zona > 2.5 ? _NedukazalIluminacionCamino : _PasoIluminacionCamino;
                    half3 incid = lerp(saturate(_LightColor0.rgb*.72 + UNITY_LIGHTMODEL_AMBIENT.rgb*.5),
                                      luz.rgb, luz.w);
                    // La bóveda concentra luz artificial en los nodos y no
                    // en el piso: ligar la lectura al albedo y atenuar sólo
                    // la visibilidad de fondo; el camino no emite.
                    if (zona > 2.5)
                    {
                        incid = saturate(incid*3.15);
                        peso *= .73;
                        apoyo *= .82+.18*irregular;
                    }
                    else
                    {
                        // Mantener surcos y grava legibles en luz baja sin emisión
                        // ni un zócalo blanco: sigue respondiendo a la luz del Paso.
                        float luzLocal = dot(incid, float3(.2126,.7152,.0722));
                        incid *= lerp(1.19,1,smoothstep(.06,.48,luzLocal));
                    }
                    color *= incid;
                }
                else
                {
                    if (elegido) color = color*1.19 + half3(.029,.022,.011)*(1-orilla);
                    float sol = saturate(dot(_LightColor0.rgb,float3(.25,.65,.1))*.61 + .39);
                    // El centro pisado mantiene el contraste. Los bordes toman el tono del suelo húmedo o tiznado.
                    half3 tinte = lerp(half3(1,.985,.975), half3(.83,.928,1.085), _NocheAldeaBosque);
                    tinte += _ClimaSenderoBosque.x * half3(.12,.014,-.057)
                        + _ClimaSenderoBosque.y * half3(-.144,-.067,.012)
                        + _ClimaSenderoBosque.z * half3(-.027,.035,.065)
                        + _ClimaSenderoBosque.w * half3(-.09,.052,.085);
                    color *= lerp(.55,1,sol) * tinte;
                    if (!piedra && !cascote)
                    {
                        color *= 1 - _ClimaSenderoBosque.y * (.24*orilla + .14*surco);
                        // La grava pisada conserva su valor bajo el humo y el reflejo del agua.
                        half veladura = dot(_ClimaSenderoBosque.xy, half2(.24,.34));
                        color *= 1 + veladura * (1 - orilla) * (1 - .72 * _NocheAldeaBosque);
                    }
                }
                if (_Decorativo > .5)
                {
                    float desgaste = saturate(borde + .32*(mancha-.52) + .29*(grano-.51));
                    apoyo *= 1-smoothstep(.28,.87,desgaste);
                    color = lerp(color,half3(.156,.122,.078)*(.54+.48*grano),.36*(1-_NocheAldeaBosque));
                }
                return half4(color*_Color.rgb,saturate(vision*apoyo*arte*peso*i.color.a*_Color.a*unionY));
            }
            ENDCG
        }
    }
    Fallback Off
}
