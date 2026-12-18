Shader "GDD/Campania/AldeaBosque"
{
    SubShader
    {
        Tags {"RenderType"="Opaque"}
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "PasoCaravana.cginc"
            float _NocheAldeaBosque;
            float _AldeaBoveda;
            sampler2D _LosasNedu;
            struct D {float4 pos:SV_POSITION;float3 p:TEXCOORD0;float3 mundo:TEXCOORD1;float3 normal:TEXCOORD2;float3 uv:TEXCOORD3;float4 color:COLOR;};
            D vert(appdata_full v)
            {
                D o;
                if(v.texcoord.z==7)
                {
                    float t=3.32*_Time.y+unity_ObjectToWorld._m03;
                    v.vertex.z+=.131*v.texcoord.x*sin(t+6*v.texcoord.x);
                    v.vertex.y+=.04*v.texcoord.x*sin(t*1.33+8*v.texcoord.x);
                }
                o.p=v.vertex.xyz;o.normal=v.normal;o.uv=v.texcoord.xyz;o.color=v.color;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.mundo=mul(unity_ObjectToWorld,v.vertex).xyz;
                return o;
            }
            float ruido(float2 p)
            {
                float3 q=frac(p.xyx*float3(.1031,.103,.0973));
                q+=dot(q,q.yzx+33.33);
                return frac((q.x+q.y)*q.z);
            }
            float4 frag(D i):SV_Target
            {
                DespejarPaso(i.mundo,i.pos.xy);
                float3 n=normalize(i.normal+.00001);
                float3 v=normalize(_WorldSpaceCameraPos-i.mundo);
                if(dot(n,v)<0)n=-n;
                float3 l=normalize(float3(-.59,.78,-.41));
                float noche=max(_AldeaBoveda,lerp(_NocheAldeaBosque,1-_PasoLuzDiurna,_NieveNodo));
                float3 c=i.color.rgb*(.43+.83*saturate(dot(n,l)));
                float2 p=float2(i.p.x+i.p.z*.83,i.p.y+.31*i.p.z);
                float polvo=ruido(floor(p*132));
                float k=i.uv.z;
                if(k==1)
                {
                    float2 bloque=float2((i.p.x+i.p.z)*5.3,i.p.y*8.2);
                    bloque.x+=.48*fmod(floor(bloque.y),2);
                    float2 arista=abs(frac(bloque)-.5);
                    c*=(.64+.55*ruido(floor(bloque)))*(1-.52*smoothstep(.37,.494,max(arista.x,arista.y)));
                }
                if(k==2)
                    c*=.87+.14*sin(144*p.y+sin(15*p.x)*2+polvo)+.1*polvo;
                if(k==3)
                {
                    float borde=max(abs(i.uv.x),abs(i.uv.y));
                    c*=.95-.29*smoothstep(.71,1,borde);
                    c*=.93+.14*ruido(floor(p*16));
                }
                if(k==4)
                {
                    float borde=min(i.uv.x,1-i.uv.x);
                    c*=(.67+.33*smoothstep(0,.11,borde))*(.66+.39*smoothstep(0,.52,i.uv.y));
                }
                if(k==8)
                {
                    float2 q=float2(i.p.x+.53*i.p.z,i.p.y-.33*i.p.z);
                    float fibra=ruido(floor(q*float2(182,54)));
                    float pliegue=sin(i.uv.x*18+sin(q.y*21)+q.x*9);
                    c*=(.75+.32*fibra+.13*pliegue)*(.65+.35*smoothstep(0,.14,min(i.uv.x,1-i.uv.x)));
                }
                c*=(.88+.21*polvo)*lerp(float3(1,.975,.948),float3(.255,.32,.47),noche);
                // Misma piedra y tintes que Boveda/Camara. Las juntas sólo cruzan los muros.
                UNITY_BRANCH if(k>=11)
                {
                    float2 uv=(i.p.xz+float2(.68,1)*i.p.y)*.235;
                    float3 piedra=tex2D(_LosasNedu,uv).rgb;
                    float talla=.42+1.17*saturate(dot(n,normalize(float3(-.6,.87,-.24))));
                    c=(.024+piedra*.69)*i.color.rgb*float3(.39,.52,.64)*talla;
                    if(k==11)
                    {
                        float2 hilada=float2((i.p.x+i.p.z)*3.17,i.p.y*5.62);
                        hilada.x+=.5*fmod(floor(hilada.y),2);
                        float2 a=abs(frac(hilada)-.5);
                        c*=(.78+.4*ruido(floor(hilada)))*(1-.56*smoothstep(.434,.497,max(a.x,a.y)));
                    }
                    if(k==13)
                    {
                        c*=float3(1.66,1,.39);
                        c+=float3(.27,.145,.042)*pow(saturate(dot(n,normalize(l+v))),15);
                    }
                    float filo=pow(1-saturate(dot(n,v)),3);
                    c=c*(.88+.23*polvo)+float3(.012,.017,.02)*filo;
                    if(k==13) c+=float3(.28,.134,.031)*BrilloDestino()*(.53+.47*PulsoDestino(_Time.y));
                }
                if(k==5)
                {
                    float brasa=.95+.046*sin(3.14*_Time.y+i.mundo.x*6);
                    float fuego=smoothstep(.19,.86,noche+.18*(i.color.r-.7));
                    float llamada=BrilloDestino()*(.56+.44*PulsoDestino(_Time.y));
                    fuego=max(fuego,llamada);
                    c=lerp(float3(.052,.037,.024),i.color.rgb*float3(1.84,1.52,1.07)*brasa,fuego);
                    c+=llamada*float3(.71,.37,.084);
                }
                if(k==6)
                {
                    c+=float3(.76,.48,.146)*pow(saturate(dot(n,normalize(l+v))),12)*(.8-.42*noche);
                    c+=noche*i.color.rgb*.26;
                }
                if(k==9)
                    c*=.86+.15*polvo+.09*sin(i.p.y*229+polvo+sin(p.x*13));
                float deposito=k==5 || k==7 ? 0 : k==8 ? .69 : k==9 ? .058 : k==10 ? .16 : .8;
                c=NieveDelPaso(c,i.mundo,deposito);
                #ifdef UNITY_COLORSPACE_GAMMA
                    c=LinearToGammaSpace(c);
                #endif
                return float4(c,1);
            }
            ENDCG
        }
    }
}
