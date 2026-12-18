Shader "GDD/Campania/ClaroBarricada"
{
    Properties
    {
        _Ceniza ("Bruma", 2D) = "gray" {}
        _Alerta ("Miradas al apuntar", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent-50" "RenderType"="Transparent" }
        Cull Off ZWrite Off Offset -1, -1
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #pragma target 3.0
            #include "PasoCaravana.cginc"
            sampler2D _Ceniza;
            float _Alerta;
            struct Datos { float4 pos:SV_POSITION; float4 color:COLOR; float3 uv:TEXCOORD0; float3 mundo:TEXCOORD4; };
            Datos vert(appdata_full v)
            {
                Datos o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.mundo=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.color = v.color;
                o.uv = v.texcoord.xyz;
                if(o.uv.z == -2 || o.uv.z == -1.5)
                {
                    if(_DestinoDirecto<.5) o.pos=float4(0,0,0,1);
                    return o;
                }
                if(o.uv.z < -2)
                {
                    float t=_Time.y*.86+o.uv.z*4.71;
                    v.vertex.xyz+=float3(.114*sin(t),.069*cos(1.3*t),.09*sin(t*.74));
                    o.pos=UnityObjectToClipPos(v.vertex);
                    o.color.a=(1-smoothstep(.05,.18,UNITY_LIGHTMODEL_AMBIENT.g))*
                        smoothstep(-.63,.74,sin(t*2.36));
                    return o;
                }
                if (o.uv.z < -.5) o.color.rgb *= .98+.09*sin(_Time.y*4+v.vertex.x);
                else o.color.rgb *= saturate(UNITY_LIGHTMODEL_AMBIENT.g * 2.5);
                return o;
            }
            float4 frag(Datos i) : SV_Target
            {
                DespejarPaso(i.mundo,i.pos.xy);
                if(abs(i.uv.z+1.5)<.24)
                {
                    float pulso=PulsoDestino(_Time.y);
                    float halo=1-smoothstep(.36,.94+.05*pulso,length(i.uv.xy));
                    return float4(i.color.rgb,i.color.a*halo*(.16+.12*pulso)*BrilloDestino());
                }
                if(abs(i.uv.z+2)<.25)
                {
                    float pulso=PulsoDestino(_Time.y);
                    float2 d=max(abs(i.uv.xy)-float2(.52,.51),0);
                    float halo=1-smoothstep(.025,.44+.04*pulso,length(d));
                    return float4(i.color.rgb,halo*halo*(.16+.085*pulso)*BrilloDestino());
                }
                if(i.uv.z < -2)
                {
                    float r=length(2*i.uv.xy-1);
                    return float4(1,.87,.22,i.color.a*(1-smoothstep(.045,.21,r)+.48*pow(saturate(1-r),2)));
                }
                if (i.uv.z < .5) return i.color;
                float2 p = 2*i.uv.xy-1;
                float t = _Time.y + unity_ObjectToWorld._m03*.73;
                if (i.uv.z>9.5)
                {
                    float halo=pow(saturate(1-length(p)),3);
                    float vela=step(29.5,i.uv.z);
                    float fase=(i.uv.z-10-20*vela)*2.39996;
                    float ritmo=_Time.y*(4.5+1.6*vela+.63*sin(fase))+fase;
                    return float4(1,.45,.034,halo*(.52+.055*sin(1.83*ritmo)+.025*sin(3.17*ritmo+fase)));
                }
                if (i.uv.z < 1.5)
                {
                    float2 uv = i.uv.xy*float2(.19,.065);
                    float ruido = tex2Dbias(_Ceniza,float4(uv + float2(t*.014,0),0,3.5)).g;
                    float onda = sin(p.x*6+t*.52)*.13 + sin(p.x*12-t*.61)*.085;
                    float borde = smoothstep(.24,.52,i.uv.y)*(1-smoothstep(.68,.97,i.uv.y));
                    p.y = (p.y-.11+onda+(ruido-.13)*.5)*1.42;
                    float velo = pow(saturate(1-dot(p,p)),1.6)*borde;
                    return float4(.069,.068,.072,velo*(.29+saturate(ruido)*.75));
                }
                float id = i.uv.z-2;
                float ciclo = frac(t*(.19+.021*id)+id*.283);
                float apertura = smoothstep(.009,.048,abs(ciclo-.58))*(1-smoothstep(.8,.96,ciclo))*
                    smoothstep(0,.07,ciclo);
                apertura = lerp(apertura,1,_Alerta);
                float sombra = 1-smoothstep(.18,.99,dot(p,p));
                p.y += p.x*.11*sin(id*4);
                p.x = abs(p.x)-.31;
                p.y -= .23*p.x-.9*p.x*p.x;
                float dist = length(float2(p.x*.72,p.y));
                float aa = clamp(fwidth(dist)*.49,.009,.102);
                float ojo = apertura*(1-smoothstep(.105*apertura-aa,.105*apertura+aa,dist));
                float ascua = exp(-dist*6.2)*apertura;
                float3 luz = lerp(float3(.62,.003,.005),float3(1.36,.036,.023),ascua);
                float3 color = lerp(float3(.005,.002,.002),luz,saturate(ojo+ascua*.76));
                return float4(color*(1+_Alerta*.36),saturate(sombra*.74+ojo+ascua*.4));
            }
            ENDCG
        }
    }
}
