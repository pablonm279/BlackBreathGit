Shader "Campania/Bosque Ardiente/Almas"
{
    Properties {
        _EscalaAlma ("Escala",Float)=1
        _Reloj ("Tiempo",Float)=0
        _Dia ("Dia",Float)=0
        _ClimaBosque ("Clima",Vector)=(0,0,0,0)
    }
    SubShader {
        Tags { "Queue"="Transparent+2" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }
        Cull Off ZWrite Off Blend One One
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float _Reloj, _Dia, _EscalaAlma;
            float4 _ClimaBosque;
            struct Entrada {float4 vertice:POSITION; float3 rumbo:NORMAL; float4 uv:TEXCOORD0;};
            struct Salida {float4 pos:SV_POSITION;float4 uv:TEXCOORD0;half3 color:COLOR0;};
            Salida vert(Entrada v) {
                Salida o;
                float parte=v.uv.w;
                float fase=v.uv.z;
                float t=fase+_Reloj*(1.05+.21*sin(fase));
                float latido=.83+.17*sin(t);
                float radio=parte<.5?.56:.206;
                radio*=_EscalaAlma*(.93+.09*sin(3.2*fase)+.05*latido);
                float3 vista=UnityObjectToViewPos(v.vertice);
                if(parte>1.5) {
                    float2 dir=mul((float3x3)UNITY_MATRIX_MV,v.rumbo).xy;
                    float2 lado=float2(-dir.y,dir.x)*rsqrt(max(1e-12,dot(dir,dir)));
                    vista.xy+=lado*v.uv.x*radio*.23*(1-.76*v.uv.y);
                }
                else vista.xy+=v.uv.xy*radio*float2(1,parte<.5?.56:1.1);
                // Adelantar el reflejo sobre la misma línea de visión evita que una ladera lo corte.
                if(parte<.5){
                    float avance=min(.78,-vista.z*.14);
                    vista.xy*=lerp(1+avance/min(-.01,vista.z),1,unity_OrthoParams.w);
                    vista.z+=avance;
                }
                o.pos=mul(UNITY_MATRIX_P,float4(vista,1));
                o.uv=float4(v.uv.xy,t,parte);
                half3 tono=lerp(half3(.018,.88,.40),half3(.025,.82,.84),.5+.5*sin(fase*2.9));
                o.color=tono*latido*(1-.24*_Dia)*(1+.32*_ClimaBosque.w);
                return o;
            }
            half4 frag(Salida i):SV_Target {
                float2 p=i.uv.xy;
                float d=dot(p,p), t=i.uv.z;
                float velo=saturate(1-d);
                if(i.uv.w<.5) return half4(i.color*.096*velo*velo,0);
                if(i.uv.w>1.5) {
                    float borde=saturate(1-p.x*p.x);
                    float cola=1-smoothstep(0,1,p.y);
                    return half4(i.color*.44*borde*borde*cola,0);
                }
                float brillo=exp2(-7*d)*.38;
                p.x+=p.y*.135*sin(t*1.7-p.y*5.6);
                p.y-=.07;
                float2 q=p*float2(1.2+.65*p.y,.78);
                float centro=exp2(-102*dot(q,q));
                float hilo=exp2(-195*pow(abs(p.x-.088*sin(6*p.y-t)),2)-10*p.y*p.y);
                return half4((i.color*(brillo+centro*2.25+hilo*.54)+min(1,i.color.g)*centro*.47)*velo,0);
            }
            ENDCG
        }
    }
}
