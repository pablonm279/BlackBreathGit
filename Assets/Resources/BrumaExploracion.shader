Shader "GDD/Campania/BrumaExploracion"
{
    Properties { _Ruido ("Ruido",2D)="gray" {} }
    SubShader
    {
        Tags {"Queue"="Transparent-20" "RenderType"="Transparent" "DisableBatching"="True"}
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _Ruido;
            float _Apertura;
            float _NieveNodo;
            float _DestinoDirecto;
            struct Datos {float4 pos:SV_POSITION; float3 uv:TEXCOORD0;float3 p:TEXCOORD1;float3 normal:TEXCOORD2;float2 pulso:TEXCOORD3;};
            float3 Inclinar(float3 p,float giro)
            {
                float s,c;
                sincos(giro,s,c);
                p.xz=float2(c*p.x+s*p.z,c*p.z-s*p.x);
                p.yz=float2(.866*p.y-.5*p.z,.5*p.y+.866*p.z);
                return p;
            }
            Datos vert(appdata_full v)
            {
                Datos o;
                float3 p=v.vertex.xyz;
                float fase=_Time.y*1.52+dot(unity_ObjectToWorld._m03_m23,float2(.77,.31));
                float giro=.21+.22*sin(fase*.74);
                float alto=.416+.026*sin(fase);
                o.pulso=float2(.5+.5*sin(fase+.53),alto);
                o.normal=v.normal;
                if(v.texcoord.z < -1.5)
                {
                    p*=1+.025*_DestinoDirecto*(.5-.5*cos(_Time.y*2.094395));
                    p=Inclinar(p,giro)+float3(0,alto,-.11);
                    o.normal=Inclinar(v.normal,giro);
                }
                // Reducir la superficie en planta un 10 %, sin escalar la interrogación.
                if(v.texcoord.z>=-1) p.xz*=sqrt(.9);
                if(v.texcoord.z>=0)
                {
                    p.x*=1+.31*_Apertura;
                    p.z*=1+.18*_Apertura;
                    p.y+=.135*_Apertura;
                }
                o.pos=UnityObjectToClipPos(float4(p,1));
                o.p=p;o.uv=v.texcoord.xyz;
                return o;
            }
            float4 frag(Datos i, float cara:VFACE):SV_Target
            {
                float capa=i.uv.z;
                float brillo=i.pulso.x;
                // Mantener legible el oro del signo, con un halo mucho mas tenue.
                float brilloSigno=IsGammaSpace() ? .67 : .414;
                float brilloHalo=IsGammaSpace() ? .31 : .076;
                float presencia=1-smoothstep(.015,.29,_Apertura);
                float llamada=.8*_DestinoDirecto*(.75-.25*cos(_Time.y*2.094395));
                if(capa< -1.5)
                {
                    clip(cara);
                    float3 normal=normalize(i.normal);
                    float frente=saturate(dot(normal,float3(0,.5,-.866)));
                    float reflejo=pow(saturate(dot(normal,normalize(float3(-.38,.69,-.62)))),13);
                    float3 oro=lerp(float3(.24,.086,.014),float3(1.36,.81,.256),frente*frente);
                    oro*=.9+.19*brillo;
                    oro+=float3(1,.91,.66)*(.11*pow(frente,10)+reflejo*.31);
                    oro+=llamada*float3(.32,.17,.027);
                    return float4(oro*brilloSigno,presencia);
                }
                if(capa<0) return float4(.045,.034,.027,.91*(1-smoothstep(0,.47,_Apertura)));
                float2 q=i.uv.xy;
                float2 semilla=unity_ObjectToWorld._m03_m23*.107+float2(.31,.79)*capa;
                float t=_Time.y*.103;
                float2 p=float2(q.x*4.7-t*(1.7+.13*capa),q.y*2.45-t*.41);
                float2 onda=tex2D(_Ruido,semilla+(p*.61+float2(.5*t,t))/64).rg-.5;
                float2 coord=semilla+(p+onda*1.42)/64;
                float grande=tex2D(_Ruido,coord).r;
                float medio=tex2D(_Ruido,coord*2.43+float2(t,-t)*.018).g;
                float fino=tex2D(_Ruido,coord*5.61+onda*.034).b;
                float n=.54*grande+.31*medio+.15*fino;
                float2 borde=q+onda*.28;
                borde.y+=.19*q.x*q.x;
                float densidad=1-smoothstep(.23,1.08,length(borde)+(.52-n)*.79);
                densidad*=1-smoothstep(.81,1,max(abs(q.x),abs(q.y)));
                densidad*=smoothstep(-.11,.07,i.p.y);
                float distancia=length(i.p.xz*float2(.81,1))+.42*(n-.5);
                float abrir=smoothstep(-.35,.22,distancia+.37-2.05*_Apertura);
                float luz=saturate(.13+.47*q.y+.62*n+.26*onda.x);
                float3 color=lerp(float3(.042,.047,.054),float3(.335,.337,.32),luz);
                color=lerp(color,lerp(float3(.025,.044,.084),float3(.39,.54,.66),luz),_NieveNodo);
                color*=clamp(.4+UNITY_LIGHTMODEL_AMBIENT.g*2.4,.39,1.08);
                // Diez por ciento menos de brillo visible antes de sumar el halo dorado.
                color*=IsGammaSpace() ? .9 : .7931;
                float2 d=float2(i.p.x,i.p.y-i.pulso.y+.7*(i.p.z+.11));
                float halo=exp(-dot(d,d)*8.6);
                color+=float3(1,.54,.14)*halo*(.12+.27*brillo+.79*llamada)*presencia*brilloHalo;
                if(capa>=5) densidad*=1-.78*halo*presencia;
                return float4(color,densidad*(.22+.59*n)*abrir*(1-smoothstep(.63,1,_Apertura)));
            }
            ENDCG
        }
    }
}
