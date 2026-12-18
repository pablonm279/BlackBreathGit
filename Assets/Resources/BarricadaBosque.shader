Shader "GDD/Campania/BarricadaBosque"
{
    Properties
    {
        _Ceniza ("Ceniza del bosque", 2D) = "gray" {}
        _EmblemaCampamento ("Campamento en el Camino", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "PasoCaravana.cginc"
            #include "UnityCG.cginc"
            #include "CaballoBosque.cginc"
            sampler2D _Ceniza;
            sampler2D _EmblemaCampamento;
            float _HoverCueva, _LuzGuia;
            struct Entrada { float4 pos:POSITION; float3 normal:NORMAL; float4 color:COLOR; float3 uv:TEXCOORD0; float4 mov:TEXCOORD1; };
            struct Datos { float4 pos:SV_POSITION; float4 color:COLOR; float3 uv:TEXCOORD0; float3 mundo:TEXCOORD1; };
            Datos vert(Entrada i)
            {
                Datos o;
                if(i.uv.z==9) AnimarCaballo(i.pos,i.normal,i.mov,_Time.y+unity_ObjectToWorld._m03*.42);
                if (i.uv.z == 6)
                {
                    float h=i.uv.y;
                    float t=_Time.y*(4.5+.63*sin(i.uv.x))+i.uv.x;
                    float altura=i.color.r*h;
                    i.pos.x+=altura*(.164*sin(t-7*h)+.085*sin(1.71*t-10*h+i.uv.x)+.06*sin(.62*t));
                    i.pos.z+=altura*.069*sin(t*1.13-5*h);
                    i.pos.y+=altura*(.134*sin(1.83*t)+.073*sin(3.17*t+i.uv.x));
                }
                float3 p = mul(unity_ObjectToWorld, i.pos).xyz;
                if (i.uv.z == 4)
                {
                    float brisa = sin(_Time.y*1.53 + p.x*4 + i.uv.y*2);
                    p.x += i.uv.y*i.uv.y*.038*brisa;
                    p.z += i.uv.y*.024*brisa;
                }
                // La parte superior está cosida al travesaño. El borde inferior queda libre.
                if (i.uv.z == 1 || i.uv.z == 5 || i.uv.z == 7)
                {
                    // Mantener fijas las presillas y expandir sólo el paño desde la costura.
                    float pulso=_DestinoDirecto*PulsoDestino(_Time.y);
                    float2 tela=float2((i.uv.x-.5)*smoothstep(0,.24,i.uv.y),-i.uv.y);
                    float2 delta=tela*(1.29*(.56/.48)*.025*pulso);
                    p+=mul((float3x3)unity_ObjectToWorld,float3(delta,delta.y*.225));
                    float t = _Time.y * 1.37 + unity_ObjectToWorld._m03;
                    float onda = sin(i.uv.x * 10 - t + i.uv.y * 3);
                    float vuelo = i.uv.y * i.uv.y * .51;
                    p.z += vuelo * (.069 * onda + .034 * sin(t * 1.6 + i.uv.x * 19));
                    p.x += vuelo * (.054 + .046 * sin(t));
                    p.y += vuelo * .024 * onda;
                }
                o.pos = UnityWorldToClipPos(p);
                o.mundo = p;
                o.uv = i.uv;
                float sol = saturate(dot(UnityObjectToWorldNormal(i.normal), normalize(float3(-.46,.8,-.41))));
                float dia = saturate(UNITY_LIGHTMODEL_AMBIENT.g * 4);
                o.color = float4(i.color.rgb * (.34 + sol * .89) * lerp(float3(.39,.45,.57),1,dia),dia);
                if(i.uv.z == 9)
                    o.color.rgb=i.color.rgb*(.51+.68*abs(dot(i.normal,normalize(float3(-.45,.82,-.5)))))*lerp(float3(.35,.41,.52),1,dia);
                if(i.uv.z == 8 || i.uv.z == 7 || i.uv.z == 9)
                {
                    float3 d=i.pos.xyz-float3(0,.23,.77);
                    float calor=(1+.08*sin(_Time.y*8.2)+.05*cos(_Time.y*12.7))/(1+2.8*dot(d,d));
                    o.color.rgb+=i.color.rgb*float3(1,.45,.12)*calor*1.6;
                }
                if(i.uv.z == 6) o.color.r=abs(i.normal.z);
                return o;
            }
            float espada(float2 p)
            {
                float2 q = float2(abs(p.x-p.y),p.x+p.y)*.707107;
                float hoja = max(max(q.x-.05+.018*q.y,q.x*1.85+q.y-.5),-q.y-.21);
                float cruz = max(q.x-.139,abs(q.y+.231)-.018-.05*q.x);
                float mango = max(q.x-.022,abs(q.y+.33)-.088);
                return min(min(hoja,cruz),min(mango,length(float2(q.x,q.y+.422))-.037));
            }
            // Zona expuesta: signo facetado y dos flechas que apuntan al centro.
            float avisoEmboscada(float2 p)
            {
                float x = abs(p.x);
                float trazo = max(x-.051-.15*p.y, max(-p.y-.163, .77*x+p.y-.361));
                float2 q = float2(x,abs(p.y+.294));
                float punto = max(max(q.x,q.y)-.065,(q.x+q.y)*.707107-.065);
                float y = abs(p.y+.153);
                float punta = max((y-.82*(x-.108))*.773, x-.246-.15*y);
                float asta = max(abs(x-.301)-.085,y-.043);
                return min(min(trazo,punto),min(punta,asta));
            }
            float grano(float2 p)
            {
                float3 q = frac(float3(p.xyx) * float3(.1031,.1030,.0973));
                q += dot(q, q.yzx + 33.33);
                return frac((q.x+q.y)*q.z);
            }
            float4 frag(Datos i) : SV_Target
            {
                DespejarPaso(i.mundo,i.pos.xy);
                float2 uv = i.uv.xy;
                float3 c = i.color.rgb;
                // El mapa de ceniza aporta manchas y fibras filtradas por distancia.
                float2 piedra = (i.mundo.xy + i.mundo.zz*float2(.34,.72))*.36;
                bool aviso = abs(i.uv.z-5) < .5;
                bool campamento = abs(i.uv.z-7) < .5;
                float tipo = aviso || campamento ? 1 : i.uv.z;
                float2 muestra = abs(tipo-1) < .5 ? uv*.44 : piedra;
                float hollin = saturate(tex2D(_Ceniza,muestra).g*4.1);
                if (tipo > 8.5)
                {
                    c*=.87+.18*hollin+.075*grano(floor(uv*float2(79,146)));
                }
                else if (tipo > 7.5)
                {
                    float costura=min(min(uv.x,1-uv.x),abs(uv.x-.5));
                    float ribete=smoothstep(.001,.016,costura);
                    float pliegue=.87+.095*sin(uv.x*41+uv.y*5)+.056*sin(uv.x*79+3*hollin);
                    c*=pliegue*(.58+.42*ribete)*(.62+.72*hollin)*(1-.59*smoothstep(.69,1,uv.y));
                }
                else if (tipo > 5.5)
                {
                    float intensidad=saturate(.94-.92*uv.y+.29*i.color.r);
                    c=lerp(float3(1.23,.094,.002),float3(1.94,1.29,.265),intensidad*intensidad);
                }
                else if (tipo > 2.5)
                {
                    c *= .5 + .86*hollin;
                }
                else if (tipo > 1.5)
                {
                    float d = length(uv);
                    float a = sin(31*d+2*uv.x+3*hollin);
                    c *= .54 + .12*a + .45*hollin;
                    c *= .48+.52*smoothstep(.005,.033,abs(uv.y-.27*uv.x+.06*hollin)+max(.28-uv.x,0));
                    c *= 1-.53*smoothstep(.72,.86,d);
                }
                else if (tipo > .5)
                {
                    float2 p = uv - float2(.5,.435);
                    p.y = -p.y * 1.09;
                    float pliegue = cos(uv.x*18+uv.y*1.6+sin(uv.y*3+_Time.y)*.26);
                    float luz = .86 + .18*pliegue - .12*sin(uv.x*27+uv.y*2);
                    float desgaste = grano(floor(uv*146));
                    float fino = 1-smoothstep(.004,.019,fwidth(uv.x));
                    float borde = min(uv.x,1-uv.x);
                    float sombra = smoothstep(.0,.092,min(borde,uv.y));
                    c *= .53+.47*sombra;
                    float d = aviso ? avisoEmboscada(p) : min(espada(p),espada(float2(-p.x,p.y)));
                    if(campamento)
                    {
                        // Aislar la tinta clara del icono original sin la placa metálica.
                        float2 q=float2(.5,.506)+p*float2(.91,.94);
                        float3 marca=tex2D(_EmblemaCampamento,q).rgb;
                        float recorte=max(abs(q.y-.506)-.248,abs(q.x-.50)-(.397-.48*(q.y-.26)));
                        d=max(recorte,(.232-marca.r)*.084);
                    }
                    d += fino*(hollin-.5)*.009;
                    float aa = max(.002, fwidth(d)*.58);
                    c *= .43 + .57*smoothstep(.003,.019,d);
                    float ribete = min(borde,uv.y);
                    float costura = 1-smoothstep(.002,.006,abs(ribete-.043));
                    costura += .6*(1-smoothstep(.001,.004,abs(ribete-.063)));
                    c = lerp(c,float3(.29,.196,.104),costura*.62*(1-smoothstep(.62,.87,uv.y)));
                    float tinta = (1-smoothstep(-aa,aa,d)) * (1-.58*fino*step(.918,desgaste));
                    float relieve = smoothstep(-.012,.003,d);
                    float3 marfil = float3(.58,.48,.345)*lerp(.64,1,i.color.a);
                    c = lerp(c,marfil*(1-.36*relieve),tinta);
                    c *= luz * (.72 + .51*hollin + fino*(desgaste-.5)*.24);
                    c *= 1-.84*smoothstep(.68,1,uv.y+.14*(hollin-.51));
                    float pulso=PulsoDestino(_Time.y);
                    c*=1.22+BrilloDestino()*(.32+.24*pulso);
                    c+=float3(.114,.067,.026)*BrilloDestino()*(1-smoothstep(0,.098,borde))*(.65+.35*pulso);
                }
                else
                {
                    // Vetado longitudinal con filtrado para el zoom del mapa.
                    float v = uv.x*14 + 1.38*sin(uv.y*6 + uv.x*4) + hollin*1.4;
                    float veta = sin(v) * sin(v*.41+uv.y*2);
                    float fino = 1-smoothstep(.86,4.3,fwidth(v));
                    c *= 1 + fino*(.48*veta-.48*pow(abs(sin(v+uv.y)),12));
                    c *= .63 + .65*hollin;
                }
                UNITY_BRANCH if (i.uv.z < -.5) c = float3(.49,.094,.027)*(.80+.20*sin(_Time.y*2+i.mundo.x*17));
                if (i.uv.z < -1.5) c = float3(1,.52,.12)*(.69+.13*sin(_Time.y*2.6)+.55*_HoverCueva);
                c=NieveDelPaso(c,i.mundo,(tipo<0 || tipo==1 || tipo==6 || tipo>8.5) ? 0 : .93);
                #ifdef UNITY_COLORSPACE_GAMMA
                    c = LinearToGammaSpace(c);
                #endif
                c += _LuzGuia * sqrt(max(c,0)) * float3(.38,.31,.21);
                return float4(c,1);
            }
            ENDCG
        }
    }
}
