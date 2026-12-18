Shader "GDD/Campania/AltarBosque"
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

            float _Fervor;
            struct Datos { float4 pos:SV_POSITION; float3 p:TEXCOORD0; float3 uv:TEXCOORD1; float3 normal:TEXCOORD2; float4 color:COLOR; float3 mundo:TEXCOORD4; };
            Datos vert(appdata_full v)
            {
                AnimarDestino(v.vertex,v.color,v.texcoord2,_Time.y);
                Datos o;
                if(v.texcoord.z>5.5)
                {
                    float h=v.texcoord.y;
                    float fase=v.texcoord.x;
                    float vela=1-step(.2,v.color.r);
                    float t=_Time.y*(4.5+1.6*vela+.63*sin(fase))+fase;
                    float altura=v.color.r*h;
                    v.vertex.y+=altura*.89*_Fervor;
                    float pulso=sin(1.83*t)+.46*sin(3.17*t+fase);
                    v.vertex.x+=altura*(1-.48*vela)*(.135*sin(t-7*h)+.065*sin(1.71*t-10*h+fase)+.056*sin(.62*t));
                    v.vertex.z+=altura*.055*sin(t*1.13-5*h);
                    v.vertex.y+=altura*(.112-.043*vela)*pulso;
                    v.color.g=(.96+.095*pulso)*max(.09,1+_Fervor);
                }
                o.pos=UnityObjectToClipPos(v.vertex);
                o.mundo=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.p=v.vertex.xyz;
                o.normal=v.normal;
                o.uv=v.texcoord.xyz;
                o.color=v.color;
                return o;
            }
            float poro(float2 p)
            {
                float3 q=frac(p.xyx*float3(.1031,.11369,.13787));
                q+=dot(q,q.yzx+19.19);
                return frac((q.x+q.y)*q.z);
            }
            float ruido(float2 p)
            {
                float2 a=floor(p),b=frac(p);
                b=b*b*(3-2*b);
                return lerp(lerp(poro(a),poro(a+float2(1,0)),b.x),
                            lerp(poro(a+float2(0,1)),poro(a+1),b.x),b.y);
            }
            // Fisura en forma de horquilla, con bordes filtrados al alejar la cámara.
            float fisura(float2 q,float aa)
            {
                float y=q.y;
                float eje=.11*y-.41*abs(y-.065)+.33*abs(y+.047)+.011;
                float ramal=-.74*y+.036-.5*abs(y-.072);
                float d=min(abs(q.x-eje),abs(q.x-ramal)+max(-y,0)+max(y-.145,0));
                float grosor=.006*(1-smoothstep(.035,.235,abs(y)));
                return (1-smoothstep(0,aa+grosor,d))*saturate(grosor/aa);
            }
            float4 frag(Datos i):SV_Target
            {
                DespejarPaso(i.mundo,i.pos.xy);
                float3 n=normalize(i.normal+1e-6);
                float3 p=i.p;
                float dia=saturate(UNITY_LIGHTMODEL_AMBIENT.g*4);
                if(i.uv.z>5.5)
                {
                    float intensidad=saturate(.79*abs(n.z)+.35-i.uv.y*.98);
                    clip(1+_Fervor-.001);
                    return float4(lerp(float3(1,.22,.005),float3(1.7,1.27,.22),intensidad)*i.color.g,1);
                }
                float3 cara=normalize(cross(ddy(p),ddx(p)));
                float3 vista=normalize(ObjSpaceViewDir(float4(p,1)));
                if(dot(cara,vista)<0) cara=-cara;
                if(dot(n,cara)<0) n=-n;
                float sol=saturate(dot(n,normalize(float3(-.53,.74,-.58))));
                float borde=pow(1-saturate(dot(n,vista)),3);
                float3 c=i.color.rgb*(.31+sol*.83+.10*borde);
                float grano=frac(sin(dot(floor(p*230),float3(12.9,74.7,51.2)))*1423.6);
                if(i.uv.z>4.5)
                {
                    float2 mosaico=float2(i.uv.x*1.38,i.uv.y*3.1+p.y*4.7);
                    float junta=smoothstep(0,.048,abs(frac(mosaico.x)*2-1));
                    float sombra=smoothstep(.33,.82,length(float2(i.uv.x,(i.uv.y-1.42)*1.24)));
                    float2 esquina=float2(abs(i.uv.x),i.uv.y);
                    float contacto=smoothstep(.10,.41,length(esquina-float2(1.36,1.28)))*
                        smoothstep(.075,.28,length(esquina-float2(1.03,.77)));
                    c*=(.56+.44*junta)*(.38+.62*sombra)*(.44+.56*contacto)*(.69+.32*grano);
                }
                else if(abs(i.uv.z-1)<.5)
                {
                    float2 uv=i.uv.xy;
                    float2 q=uv+float2(.39,-.26)*p.z;
                    float aa=max(.002,length(fwidth(uv))*.54);
                    float fino=1-smoothstep(.008,.048,aa);
                    float moteado=ruido(q*32);
                    float tierra=.54*ruido(q*5)+.28*ruido(q*13)+.18*moteado;
                    float vena=sin(p.y*28+p.x*17+9*tierra+grano*.32*fino);
                    float bajo=1-smoothstep(.43,.99,uv.y+.23*(tierra-.5));
                    float depositos=smoothstep(.59,.79,tierra+.18*bajo+.12*(1-i.color.r));
                    float desgaste=saturate(.23*bajo+.49*depositos+.17*smoothstep(.72,.94,moteado)*fino);
                    c*=lerp(1,float3(.39,.29,.16),desgaste);
                    float2 roto=uv+float2(.039*(moteado-.5)+.013*(ruido(q*95)-.5),0);
                    float grieta=fisura(roto-float2(-.372,1.49),aa);
                    grieta+=fisura((roto-float2(-.409,2.79))*float2(-1.5,1.65),aa*1.6);
                    c*=1-.65*grieta*(1-smoothstep(1.28,1.49,p.z));
                    float capucha=1-smoothstep(.07,.23,length((p-float3(0,2.55,1.19))*float3(1,.62,1.48)));
                    c*=(.97+(.13*(grano-.5)-.078*pow(abs(vena),12))*fino)*(1-.55*capucha);
                }
                else if(abs(i.uv.z-3)<.5)
                {
                    float trama=.58*ruido(i.uv.xy*8)+.42*ruido(i.uv.xy*32);
                    c*=.85+.23*trama+.06*grano;
                    c=lerp(c,float3(.13,.088,.049),.18*smoothstep(.43,.9,trama)*(1-smoothstep(.97,1.66,i.uv.y)));
                }
                float t=_Time.y*4+p.x;
                float3 q=float3(abs(p.x),p.y,p.z);
                float fuego=1/(1+9*dot(q-float3(.85,2.27,1.03),q-float3(.85,2.27,1.03)));
                float vela=1/(1+8*dot(q-float3(1.18,.54,1.02),q-float3(1.18,.54,1.02)));
                float3 luz=float3(1,.49,.085)*(1+.093*sin(t)+.052*sin(2.74*t))*(fuego*1.52+vela*1.16)*max(.04,1+_Fervor);
                c=c*lerp(float3(.22,.29,.43),1,dia)+(c+.034)*luz;
                c=NieveDelPaso(c,i.mundo,i.uv.z==5 ? .76*(1-saturate(vela*1.58)) : .68);
                c=RealzarDestino(c,n,vista,i.color.a,float3(1,.58,.16));
                #ifdef UNITY_COLORSPACE_GAMMA
                    c=LinearToGammaSpace(c);
                #endif
                return float4(c,1);
            }
            ENDCG
        }
    }
}
