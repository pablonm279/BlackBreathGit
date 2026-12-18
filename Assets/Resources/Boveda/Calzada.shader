Shader "Campania/Nedukazal/Calzada"
{
 Properties {
    _MainTex("Basalto",2D)="gray"{}
    _Color("Estado",Color)=(1,1,1,1)
    _EmissionColor("Realce",Color)=(0,0,0,0)
    _CaminoRecorrido("Recorrido",Float)=0
 }
 SubShader {
 Tags {"Queue"="Transparent-20" "RenderType"="Transparent"}
 Pass {
 Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 Offset -1,-1
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float4 _Color,_EmissionColor,_CaminoVisionPantalla;
 float _CaminoRecorrido,_CaminoVisionSuavizado,_CaminoVisionActiva,_CaminoVisionDebug;
 struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float4 screen:TEXCOORD1;float3 world:TEXCOORD2;float alpha:TEXCOORD3;};
 V vert(appdata_full a){
    V o;
    o.pos=UnityObjectToClipPos(a.vertex);
    o.screen=ComputeScreenPos(o.pos);
    o.world=mul(unity_ObjectToWorld,a.vertex).xyz;
    o.uv=a.texcoord.xy;
    o.alpha=a.color.a;
    return o;
 }
 float4 frag(V i):SV_Target {
    float2 d=(i.screen.xy/i.screen.w-_CaminoVisionPantalla.xy)/max(.0001,_CaminoVisionPantalla.zw);
    float vision=1-smoothstep(.91,1+max(.06,_CaminoVisionSuavizado),length(d));
    vision=lerp(1,max(vision,max(_CaminoRecorrido,_CaminoVisionDebug)),_CaminoVisionActiva);
    float2 uv=i.uv;
    float e=abs(uv.y*2-1);
    float grano=tex2D(_MainTex,i.world.xz*.54).r;
    float piedra=tex2D(_MainTex,i.world.xz*.2).g;
    float desgaste=saturate(grano*6);
    // Dos hileras de adoquines con juntas desplazadas y un canto de bronce.
    float seccion=floor(uv.x*1.78);
    float azar=frac(sin(seccion*91.17)*457.21);
    float division=.37+azar*.26;
    float mitad=smoothstep(division-.021,division+.021,uv.y);
    float u=uv.x*4.1+(uv.y-.5)*.17+mitad*(.26+.29*azar)+grano*.32;
    float mella=frac(sin(floor(uv.x*11.2)+mitad*32.7)*3234.35);
    float borde=e+(.45-desgaste)*.19+max(0,mella-.68)*.44;
    float rotura=1-smoothstep(.004,.024,abs(uv.y-division));
    float linea=1-smoothstep(.016,.068,abs(borde-.67));
    float f=frac(u);
    float aa=clamp(fwidth(uv.x*4.1),.015,.42);
    float junta=1-smoothstep(.006,.04+aa*.55,min(f,1-f));
    float tono=frac(sin(floor(u)*31.7)*431.35);
    float luz=lerp(.56,1.08,saturate(dot(_Color.rgb,float3(.32,.6,.08))));
    float3 color=lerp(float3(.31,.252,.175),float3(.125,.164,.19),_CaminoRecorrido);
    float3 piedraBase=color*(.35+tono*.33+desgaste*.33+piedra*1.88);
    float3 metal=lerp(float3(.58,.35,.105),float3(.24,.21,.157),_CaminoRecorrido);
    float3 c=lerp(piedraBase,piedraBase*.36,smoothstep(.54,.635,borde));
    c=lerp(c,metal,linea*(.54+desgaste*.4));
    c*=1-max(junta*.62,rotura*.51);
    c*=.75+.25*smoothstep(.012,.105,grano);
    c+=float3(.061,.048,.026)*smoothstep(.76,.93,desgaste)*saturate(1-borde);
    c*=luz*(.48+.52*saturate(_Color.rgb));
    c+=_EmissionColor.rgb*(.19+.45*linea);
    float alpha=(1-smoothstep(.75,.99,borde))*i.alpha*vision*_Color.a;
    return float4(c,alpha);
 }
 ENDCG
 }
 }
}
