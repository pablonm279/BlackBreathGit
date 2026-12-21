Shader "Campania/Nedukazal/Velo"
{
 Properties { _MainTex("Polvo",2D)="white"{} _Huellas("Luz",2D)="black"{} }
 SubShader {
 Tags { "Queue"="Transparent" }
 Pass {
 Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float _Masacre,_Hora,_Fundido;
 float4 _Suspension;
 struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float3 d:TEXCOORD1;};
 V vert(appdata_full a){
    V o;
    float2 d=a.texcoord1.xy;
    float t=_Hora+d.y;
    float3 p=a.vertex.xyz;
    float f=frac(t*.31);
    if(d.x<.5){
        p.x+=.78*sin(t*.52);
        p.y+=.44*cos(t*.5);
    }else if(d.x<2.5){
        // Remolinos lentos de hollín y puntos rojos que se elevan a ritmos distintos.
        float semilla=frac(d.y*12.731);
        float remolino=sin(d.y*5.27);
        bool humo=d.x<1.5;
        f=frac(t*(humo?.15+.105*semilla:.32+.31*semilla));
        float giro=remolino*4+f*7.1+sin(.87*_Hora+p.x)*.85;
        float ancho=(.17+.3*semilla)*smoothstep(0,.5,f);
        p.xz+=float2(sin(giro),.55*cos(giro))*ancho;
        p.y+=f*(humo?2.55+semilla:1.18+1.32*semilla);
        if(!humo) p.x+=(a.texcoord.y-.5)*.041*cos(giro);

        if(humo){
            p.x+=(a.texcoord.x-.5)*(1.52*f-.67);
            p.x+=.38*f*sin(_Hora*.91+p.z);
        }
    }else if(d.x<3.5){
        p.x+=2*sin(t*.16);
        p.y+=_Masacre*((a.texcoord.y-.5)*1.65+.32*sin(p.x*.61+t*.37));
    }
    if(d.x>3.5){
        float giro=_Hora*.87+_Suspension.w;
        p.xz+=(_Suspension.y-p.y)*float2(.009*sin(giro),.004*cos(giro));
    }
    o.pos=UnityObjectToClipPos(float4(p,1));
    o.uv=a.texcoord.xy;
    o.d=float3(d,f);
    return o;
 }
 float4 frag(V i):SV_Target{
    float m=_Masacre;
    float3 d=i.d;
    float t=_Hora+d.y;
    float a=saturate(1-length(i.uv*2-1));
    float f=sin(d.z*3.14159);
    float r=tex2D(_MainTex,i.uv*.53+float2(t*.047,t*.02)).r;
    if(d.x<.5)return float4(.48,.52,.56,a*(.19+.15*sin(t*2)));
    if(d.x<1.5){
        float2 q=i.uv*2-1;
        float2 flujo=float2(.04*sin(t*1.8+q.y*4),-.125*t);
        float ruido=tex2D(_MainTex,q*.22+flujo).g;
        q.x+=.24*sin(q.y*4+t*1.6)*(.35+d.z)+.13*sin(q.y*8+t*2.8);
        q.y+=.13*sin(q.x*6+t*1.8);
        float borde=saturate(1-dot(q,q));
        float velo=borde*borde*(.24+.76*smoothstep(.046,.23,ruido+r));
        return float4(.0005,.00045,.00083,velo*f*m*.82);
    }
    if(d.x<2.5){
        float latido=.71+.29*sin(t*8.7+d.z*9);
        float chispa=a*a*(.16+.84*a*a);
        float3 carmin=lerp(float3(.73,.002,.009),float3(2.05,.026,.018),a*a);
        return float4(carmin,m*f*latido*chispa);
    }
    if(d.x<3.5){
        // Variación atmosférica sólo en los jirones de mundo ya existentes:
        // granate apagado, sin añadir una capa de pantalla ni tocar la visibilidad.
        float jiron=.70+.30*sin(t*.51+i.uv.x*6+4*r);
        float3 niebla=lerp(float3(.12,.17,.20),float3(.168,.081,.096),m*.56);
        return float4(niebla,a*(.064+r*.56)*(1+m*.09*jiron));
    }
    float pulso=.5+.5*sin(_Hora*2.4+_Suspension.w);
    float halo=a*a*(.31+.12*pulso);
    return float4(1.22,.46,.095,halo*(1-_Fundido));
 }
 ENDCG
 }
 }
}
