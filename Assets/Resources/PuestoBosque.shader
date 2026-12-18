Shader "GDD/Campania/PuestoBosque"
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
            #include "CaballoBosque.cginc"
            struct Datos { float4 pos:SV_POSITION; float3 p:TEXCOORD0; float3 uv:TEXCOORD1; float3 n:TEXCOORD2; float4 color:COLOR; float3 mundo:TEXCOORD4; };
            Datos vert(appdata_full v)
            {
                AnimarDestino(v.vertex,v.color,v.texcoord2,_Time.y);
                Datos o;
                float t=_Time.y+unity_ObjectToWorld._m03*.42;
                AnimarCaballo(v.vertex,v.normal,v.texcoord1,t);
                if(v.texcoord.z==3)
                    v.vertex.z+=.048*v.texcoord.y*sin(t*2.3+v.vertex.x*3.4);
                o.pos=UnityObjectToClipPos(v.vertex);
                o.mundo=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.p=v.vertex.xyz;
                o.n=v.normal; o.color=v.color; o.uv=v.texcoord.xyz;
                return o;
            }
            float moteado(float2 p)
            {
                float2 a=floor(p),b=frac(p);
                b=b*b*(3-2*b);
                float4 v=frac(sin(dot(a,float2(19.17,67.91))+float4(0,19.17,67.91,87.08))*10247);
                return lerp(lerp(v.x,v.y,b.x),lerp(v.z,v.w,b.x),b.y);
            }
            float4 frag(Datos i):SV_Target
            {
                DespejarPaso(i.mundo,i.pos.xy);
                float3 p=i.p;
                float3 n=normalize(i.n+.00001);
                float3 vista=normalize(ObjSpaceViewDir(float4(p,1)));
                if(dot(n,vista)<0)n=-n;
                float sol=saturate(dot(n,normalize(float3(-.52,.84,-.48))));
                float dia=saturate(UNITY_LIGHTMODEL_AMBIENT.g*3.2);
                float3 tono=lerp(i.color.rgb,dot(i.color.rgb,float3(.299,.587,.114)),.28);
                float3 c=tono*(.36+.77*sol)*lerp(float3(.34,.40,.52),1,dia);
                float grano=frac(sin(dot(floor(p*165),float3(13.52,47.67,51.2)))*1215.4);
                float2 superficie=p.xy+float2(.32,.83)*p.z;
                float suciedad=.56*moteado(superficie*8)+.44*moteado(superficie*27);
                c*=(.82+.32*suciedad)*(.89+.20*grano);
                if(abs(i.uv.z-2)<.5)
                {
                    float v=p.y*122+sin(7*p.x)+sin(p.x*11+p.y*31)+p.z*42+3*suciedad;
                    c*=(.86+.17*sin(v)+.16*grano)*(.57+.43*smoothstep(0,.17,1-abs(i.uv.y)));
                }
                if(abs(i.uv.z-3)<.5)
                    c*=(.68+.28*grano+.21*suciedad)*(.73+.27*sin(i.uv.x*3.14159))*(1-.36*i.uv.y*suciedad);
                float3 q=float3(abs(p.x),p.y,p.z)-float3(1.178,.98,.504);
                float farol=1/(1+9*dot(q,q));
                c+=(tono+.042)*float3(1,.41,.074)*farol*(.79+.09*sin(_Time.y*4+p.x));
                if(abs(i.uv.z-4)<.5)
                {
                    float pelo=moteado(i.uv.xy*float2(36,127));
                    c*=.85+.17*pelo+.13*smoothstep(.23,.79,p.y);
                }
                if(i.color.r>.61 && i.color.g<.49 && i.color.b<.097 && farol>.73)
                    c=float3(1.03,.56,.19);
                c=NieveDelPaso(c,i.mundo,i.uv.z==4 ? 0 : .85);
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
