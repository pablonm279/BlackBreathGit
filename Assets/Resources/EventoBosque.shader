Shader "GDD/Campania/EventoBosque"
{
    Properties { _Salvamento ("Mochila de salvamento", Float) = 0 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "DisableBatching"="True" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "PasoCaravana.cginc"
            float _Salvamento;
            struct Datos {
                float4 pos:SV_POSITION; float3 p:TEXCOORD0; float3 uv:TEXCOORD1;
                float3 normal:TEXCOORD2; float3 mundo:TEXCOORD3;float4 color:COLOR;
                float modo:TEXCOORD4;
            };
            float2 rotar(float2 p,float a)
            {
                float s,c;sincos(a,s,c);
                return float2(c*p.x-s*p.y,s*p.x+c*p.y);
            }
            Datos vert(appdata_full v)
            {
                AnimarDestino(v.vertex,v.color,v.texcoord2,_Time.y);
                Datos o;
                float t=_Time.y+dot(unity_ObjectToWorld._m03_m23,float2(.81,.43));
                float4 m=v.texcoord1;
                float modo=abs(m.w);
                float3 d=m.xyz,n=v.normal;
                float viento=sin(1.83*t)+.33*sin(4.21*t);
                if(modo==5)
                {
                    // Pausas entre miradas, con un picoteo breve hacia el camino.
                    float mirar=smoothstep(.35,.94,sin(t*1.54-.31));
                    float volver=smoothstep(.55,.96,sin(t*2.31+.4));
                    float giro=-.92*mirar+.61*volver+.038*sin(t*3.4);
                    float bajar=-.46*pow(saturate(sin(1.36*t-1.7)),12)+.055*cos(t*2.6);
                    d.xy=rotar(d.xy,bajar);n.xy=rotar(n.xy,bajar);
                    d.xz=rotar(d.xz,giro);n.xz=rotar(n.xz,giro);
                }
                else if(modo==4)
                {
                    float a=sign(m.w)*pow(saturate(cos(t*1.08-2.4)),8)*(.61+.18*sin(t*14));
                    d.yz=rotar(d.yz,-a);n.yz=rotar(n.yz,-a);
                    d.xy=rotar(d.xy,-abs(a)*.48);n.xy=rotar(n.xy,-abs(a)*.48);
                }
                else if(modo==3)
                {
                    float a=.104*sin(2.12*t)+.034*sin(t*3.6);
                    d.xy=rotar(d.xy,a);n.xy=rotar(n.xy,a);
                }
                else if(modo>0)
                {
                    float a=(modo==1?.043:.134)*(viento+.55*sin(m.x*5+t*3.5));
                    d.yz=rotar(d.yz,a);n.yz=rotar(n.yz,a);
                }
                float3 p=v.vertex.xyz+d-m.xyz;
                o.p=v.vertex.xyz;o.normal=n;o.uv=v.texcoord.xyz;o.modo=modo;o.color=v.color;
                o.mundo=mul(unity_ObjectToWorld,float4(p,1)).xyz;
                o.pos=UnityWorldToClipPos(o.mundo);
                return o;
            }
            float4 frag(Datos i):SV_Target
            {
                DespejarPaso(i.mundo,i.pos.xy);
                float3 n=normalize(i.normal+.00001);
                float3 v=normalize(_WorldSpaceCameraPos.xyz-i.mundo);
                if(dot(n,v)<0)n=-n;
                float3 l=normalize(float3(-.45,.82,-.49));
                float dia=saturate(UNITY_LIGHTMODEL_AMBIENT.g*3.6);
                float3 p=i.p;
                float grano=frac(sin(dot(floor(p*168),float3(15.69,43.61,81.72)))*12734);
                float3 c=i.color.rgb*(.45+.76*saturate(dot(n,l)))*lerp(float3(.39,.43,.53),1,dia);
                if(_Salvamento>.5 && i.modo==0)
                {
                    float veta=sin(dot(p,float3(31,18,21))+.7*sin(p.y*43+p.x*7));
                    c*=.84+.26*grano+.063*veta;
                    float reflejo=saturate(dot(n,normalize(l+v)));
                    if(i.uv.z==7)
                        c+=float3(.49,.36,.18)*pow(reflejo,21)+i.color.rgb*.18;
                    else
                        c+=float3(.046,.035,.028)*pow(reflejo,9)*dia;
                }
                else if(i.modo==0 && i.uv.z<2.5)
                {
                    float veta=p.y*122+p.z*81+sin(p.x*5+p.y*24)*1.41+sin(p.y*32+p.x*7);
                    float vetaFina=sin(veta*3.97+sin(veta*1.21)*3);
                    c*=.73+.136*sin(veta)+.135*sin(veta*2.37)+.085*vetaFina+grano*.24;
                    c*=1-.52*exp(-dot(p.xy-float2(-.655,2.23),p.xy-float2(-.655,2.23))*18);
                }
                if(i.uv.z==5)
                {
                    float borde=max(abs(i.uv.x),abs(i.uv.y));
                    float fibra=sin(p.x*93+sin(p.y*33))*sin(p.y*135-p.x*51);
                    float mancha=.5+.25*sin(p.x*31+p.y*17)+.25*cos(p.y*45-p.x*14);
                    c*=(.79+.32*grano+.068*fibra)*(1-.51*smoothstep(.33,.53,borde+.064*mancha));
                    c*=1-.23*smoothstep(.72,.98,mancha+.18*grano);
                    c*=.86+.17*smoothstep(-.46,.34,i.uv.y);
                }
                if(i.modo>=4)
                {
                    float reflejo=pow(saturate(dot(n,normalize(l+v))),14);
                    c+=float3(.029,.039,.058)*reflejo*(.45+.55*dia);
                }
                float llama=.98+.06*sin(_Time.y*7)+.047*cos(_Time.y*11.3);
                float3 q=p-float3(1.298,1.25,1.046);
                float luz=llama/(1+7*dot(q,q));
                c+=(i.color.rgb+.069)*float3(1,.46,.092)*luz*1.15*(1-_Salvamento);
                if(i.modo==3 && i.color.r>.54)
                    c=lerp(float3(1.13,.36,.047),float3(1.72,1.07,.44),1-smoothstep(0,.21,abs(q.y)))*llama;
                c=NieveDelPaso(c,i.mundo,i.modo>=3 || i.uv.z==5 ? 0 : .79);
                c=RealzarDestino(c,n,v,i.color.a,float3(1,.58,.16));
                #ifdef UNITY_COLORSPACE_GAMMA
                    c=LinearToGammaSpace(c);
                #endif
                return float4(c,1);
            }
            ENDCG
        }
    }
}
