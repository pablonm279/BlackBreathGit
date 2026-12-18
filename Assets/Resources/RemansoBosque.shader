Shader "GDD/Campania/RemansoBosque"
{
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
            struct Datos { float4 pos:SV_POSITION; float3 p:TEXCOORD0; float3 uv:TEXCOORD1; float3 normal:TEXCOORD2; float4 color:COLOR; float3 mundo:TEXCOORD4; };
            float hash(float2 p)
            {
                float3 q=frac(p.xyx*float3(.1031,.103,.0973));
                q+=dot(q,q.yzx+33.33);
                return frac((q.x+q.y)*q.z);
            }
            float ruido(float2 p)
            {
                float2 a=floor(p),b=frac(p);
                b=b*b*(3-2*b);
                return lerp(lerp(hash(a),hash(a+float2(1,0)),b.x),
                            lerp(hash(a+float2(0,1)),hash(a+1),b.x),b.y);
            }
            // Dos trenes de ondas de distinta duración y origen por ciclo, separados por pausas.
            float ondas(float2 p,float t)
            {
                float ciclo=floor(t/8.7);
                float fase=t-8.7*ciclo;
                float segunda=step(4.1,fase);
                float id=2*ciclo+segunda;
                float edad=fase-4.1*segunda-.32-.63*hash(float2(id,32));
                float2 centro=float2(.16,1.085)+float2(.41,.245)*
                    float2(sin(id*2.85+1.08),cos(id*3.7+.88));
                float radio=length(p-centro);
                float frente=edad*(.44+.078*segunda)-radio;
                float atenuacion=smoothstep(0,.16,edad)*(1-smoothstep(1.16,2.15,edad));
                float anillos=smoothstep(-.045,.033,frente)*(1-smoothstep(.034,.47,frente));
                return atenuacion*anillos*sin(55*frente)*smoothstep(.006,.09,radio);
            }
            Datos vert(appdata_full v)
            {
                AnimarDestino(v.vertex,v.color,v.texcoord2,_Time.y);
                Datos o;
                float3 p=v.vertex.xyz;
                float t=_Time.y+abs(unity_ObjectToWorld._m03)*.87;
                float tipo=v.texcoord.z;
                if(tipo==1)
                    p.y+=.012*ondas(p.xz,t)*(1-smoothstep(.76,1,v.texcoord.x));
                if(tipo==3 || tipo==5)
                {
                    float brisa=sin(2.7*p.x+1.72*t+p.z)+.37*sin(p.z*5.8+t*2.5);
                    p.x+=.032*brisa*v.texcoord.y;
                    p.y+=.011*sin(p.x*3+t*2.18)*v.texcoord.y;
                }
                o.pos=UnityObjectToClipPos(float4(p,1));
                o.mundo=mul(unity_ObjectToWorld,float4(p,1)).xyz;
                o.p=p; o.uv=v.texcoord.xyz;o.normal=v.normal;o.color=v.color;
                return o;
            }

            float3 Agua(float3 p,float r,float t)
            {
                float2 q=p.xz;
                float atenua=1-smoothstep(.73,1,r);
                float suave=ruido(q*float2(6,29)+float2(t*.28,t*.36));
                float ola=ondas(q+float2(.009,.017)*(suave-.5),t)*atenua;
                float2 reflejo=q+float2(.026,.097)*(suave-.5)+float2(.018,.054)*ola;
                float sombra=smoothstep(-.68,.51,reflejo.x+ruido(reflejo*9)*.54-.28);
                float3 agua=lerp(float3(.016,.052,.046),float3(.037,.122,.124),sombra);
                float arena=ruido(q*27);
                float3 fondo=lerp(float3(.042,.047,.026),float3(.185,.153,.091),arena);
                agua=lerp(agua,fondo,smoothstep(.52,1,r)*.83);
                float cielo=smoothstep(.29,.8,ruido(reflejo*float2(3,6))*.49+reflejo.y*.48-.3);
                agua+=float3(.21,.26,.29)*cielo*sombra*(1-smoothstep(.72,1,r));
                float detalle=ruido(reflejo*float2(9,102)+float2(t*.22,0));
                agua+=float3(.22,.205,.156)*smoothstep(.69,.91,detalle)*cielo*sombra;
                float filtro=1-smoothstep(.045,.147,length(fwidth(q)));
                agua*=1+.38*min(0,ola)*filtro;
                agua+=float3(.22,.22,.176)*pow(saturate(ola),5)*filtro*(.41+.92*suave);
                return agua;
            }
            float4 frag(Datos i):SV_Target
            {
                DespejarPaso(i.mundo,i.pos.xy);
                float3 p=i.p;
                float tipo=i.uv.z;
                float dia=saturate(UNITY_LIGHTMODEL_AMBIENT.g*4);
                float t=_Time.y+abs(unity_ObjectToWorld._m03)*.87;
                float3 n=normalize(i.normal+.00001);
                if(dot(n,ObjSpaceViewDir(float4(p,1)))<0)n=-n;
                float sol=saturate(dot(n,normalize(float3(.54,.79,-.39))));
                float3 c=i.color.rgb*(.47+.83*sol);
                float2 q=p.xz+p.y*float2(.34,1.87);
                float grano=hash(floor(q*212));
                if(abs(tipo-1)<.5)
                    c=Agua(p,i.uv.x,t);
                else if(abs(tipo-2)<.5)
                {
                    float moteado=.56*ruido(q*15)+.44*ruido(q*48);
                    clip(.88-i.uv.x+.49*(moteado-.5)+.19*(grano-.5));
                    c*=.42+.67*moteado+.42*grano;
                    c*=.51+.49*smoothstep(.19,.92,length(p.xz-float2(-1.19,1.46)));
                    c*=.44+.56*smoothstep(.12,.58,abs(p.x-1.61+.57*(p.z-1.03)));
                    c*=.41+.59*smoothstep(.24,.75,length(p.xz-float2(-1.22,.18)));
                }
                else if(abs(tipo-4)<.5)
                {
                    float fibra=sin(i.uv.x*133+sin(i.uv.y*11)*1.8+ruido(q*25)*3);
                    c*=.73+.19*fibra+.29*grano;
                }
                else if(abs(tipo-3)<.5 || abs(tipo-5)<.5)
                {
                    c*=.82+.31*grano;
                    if(tipo>4.5)c*=.48+.61*smoothstep(.75,2.53,p.y+.36*p.x);
                }
                else if(abs(tipo-6)<.5)
                {
                    c*=.5+.34*grano+.48*ruido(q*14);
                    c*=.66+.34*smoothstep(-.39,.16,i.uv.y);
                }
                else if(tipo>7.5)
                {
                    float brillo=saturate(dot(n,normalize(float3(.36,.86,-.49))));
                    c=c*(.92+.15*grano)+float3(.22,.16,.097)*pow(brillo,18);
                }
                else if(tipo>6.5)
                {
                    float anillo=length(i.uv.xy);
                    float anillos=sin(34*anillo+.8*sin(i.uv.y*6));
                    c*=.72+.24*anillos+.17*grano;
                    c*=1-.76*smoothstep(.82,.89,anillo);
                    c*=1-.6*smoothstep(.23,.88,anillo)*(1-smoothstep(.012,.035,abs(i.uv.x+.42*i.uv.y)));
                }
                else c*=.81+.29*grano;
                c*=lerp(float3(.31,.4,.57),1,dia);
                c=NieveDelPaso(c,i.mundo,tipo==1 || tipo>7.5 ? 0 : .89);
                if(_NieveNodo>.5 && tipo==1)
                {
                    float borde=smoothstep(.64,.93,i.uv.x+.15*(ruido(q*12)-.5));
                    float3 hielo=lerp(float3(.18,.32,.4),float3(.58,.71,.78),i.uv.x)*(.8+.23*grano);
                    c=lerp(c*float3(.76,1.12,1.41),hielo*lerp(.16,1,_PasoLuzDiurna),borde);
                }
                c=RealzarDestino(c,n,normalize(ObjSpaceViewDir(float4(p,1))),.9*i.color.a,float3(.96,.84,.25));
                #ifdef UNITY_COLORSPACE_GAMMA
                    c=LinearToGammaSpace(c);
                #endif
                return float4(c,1);
            }
            ENDCG
        }
    }
}
