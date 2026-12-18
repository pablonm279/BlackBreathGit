Shader "Campania/Nedukazal/Boveda"
{
 Properties {
 [HideInInspector] _Fundido("Visibilidad",Float)=0
 [HideInInspector] _Escribir("Profundidad",Int)=1
 [HideInInspector] _Recorte("Caras",Int)=0
  _MainTex("Losas",2D)="white"{} _Huellas("Luz",2D)="black"{} }
 SubShader {
 Pass {
 Cull [_Recorte]
 ZWrite [_Escribir]
 Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex,_Huellas;
 float _Fundido;
 float4 _Suspension;
 float _Masacre,_Hora,_Tipo,_Norte;
 float3 _Centro;
 struct V {float4 pos:SV_POSITION;float4 d:TEXCOORD0;float3 mundo:TEXCOORD1;float2 perfil:TEXCOORD2;};
 V vert(appdata_full a) {
    V o;
    o.d=a.texcoord1; o.perfil=a.texcoord.xy;
    o.mundo=mul(unity_ObjectToWorld,a.vertex).xyz;
    if(_Tipo>1.5 && o.d.x>7.5 && o.d.x<9.5){
        float t=_Hora*2.75+o.d.z;
        o.mundo.y+=.0084*sin(t)*o.d.w;
        o.mundo.z-=.0114*cos(t)*o.d.w;
        o.mundo.x+=.0076*sin(.57*t)*o.d.w;
    }
    if(_Tipo>1.5 && o.d.x>5 && o.d.x<7.5){
        // Desfase por criatura, con el mismo movimiento para el cráneo y los ojos.
        float ciclo=frac(_Hora/7.4+o.d.z);
        float ataque=smoothstep(.05,.98,_Masacre);
        float cuerpo=smoothstep(.09,.32,ciclo)*(1-smoothstep(.68,.91,ciclo))*ataque;
        float manos=smoothstep(.015,.16,ciclo)*(1-smoothstep(.79,.98,ciclo))*ataque;
        float apoyo=saturate(-o.d.w);
        float cabeza=saturate(o.d.w);
        float t=_Hora*2.52+o.d.z*6.28;
        float alza=lerp(-.76,.276,cuerpo)+.019*sin(t)*cuerpo;
        float agarre=lerp(-.31,.208,manos)+.102*sin(manos*3.14159);
        o.mundo.y+=lerp(alza,agarre,apoyo)+cabeza*.015*cos(t)*cuerpo;
        o.mundo.z+=(1-apoyo)*(.16*(1-cuerpo)-.037*cabeza*sin(.72*t)*cuerpo)
                  +apoyo*.26*(1-smoothstep(.57,1,manos));
        o.mundo.x+=(1-apoyo)*(.031+.041*cabeza)*sin(.76*t)*cuerpo;
    }
    if(_Tipo>1.5 && o.d.x>11.5 && o.d.x<12.5){
        float suelto=1-o.perfil.y;
        o.mundo.x+=suelto*.066*sin(_Hora*1.3+o.d.y+o.perfil.y*4);
        o.mundo.z-=suelto*.11;
    }
    if(_Suspension.w>0){
        float t=_Hora*.87+_Suspension.w;
        float brazo=_Suspension.y-o.mundo.y;
        o.mundo.xz+=brazo*float2(.009*sin(t),.004*cos(t));
    }
    o.pos=UnityWorldToClipPos(o.mundo);
    if(_Tipo>1.5 && (o.d.x==9 || o.d.x==7)){
        float2 pixel=2*o.pos.w/_ScreenParams.xy;
        float escala=UNITY_MATRIX_P._m11/max(.001,pixel.y);
        float radio=o.d.x==7?clamp(.026*escala,1.55,3.65):clamp(.0105*escala,1.14,2.65);
        // Despejar el arco de la ceja sin atravesar los apoyos del cuerpo.
        o.pos=UnityWorldToClipPos(o.mundo+.012*normalize(_WorldSpaceCameraPos-o.mundo));
        float2 delta=(o.perfil-.5)*2*radio;
        delta.x+=o.d.y*max(0,1.54-.016*escala);
        o.pos.xy+=delta*pixel;
    }
    return o;
 }
 float4 frag(V i):SV_Target {
    float mat=_Tipo>1.5 ? round(i.d.x) : 0;
    if(mat==6 || mat==7)clip(_Masacre-.025);
    if(mat==7 || mat==9){
        float r=length(i.perfil*2-1);
        clip(.99-r);
        float rojo=(1-smoothstep(.72,1,r))*(.94+.06*cos(_Hora*3+i.d.z));
        return float4(1.56,.004,.001,rojo*(1-_Fundido)*smoothstep(.14,.6,_Masacre));
    }
    if(mat==12){
        // Paño de luto. Corona geométrica, bordado opaco y desgarros desiguales.
        float2 q=i.perfil;
        float x=abs(q.x-.5);
        float fibra=tex2D(_MainTex,q*float2(.83,.54)).r;
        float corte=.085+.13*x+.04*sin(q.x*31+i.d.y)+.062*sin(q.x*14)+fibra*.21;
        corte+=.18*(1-smoothstep(.002,.048,abs(q.x-.29)));
        clip(q.y-corte);
        float orla=1-smoothstep(.008,.029,abs(x-.433));
        float diamante=abs(x+abs(q.y-.61)*2.2-.265);
        float corona=1-smoothstep(.014,.042,diamante);
        float asta=(1-smoothstep(.011,.032,x))*step(.33,q.y)*step(q.y,.85);
        float pliegue=.72+.21*cos(q.x*18+sin(q.y*6+i.d.y))+.84*fibra;
        float3 tela=lerp(float3(.005,.035,.04),float3(.26,.148,.049),max(orla,max(corona,asta)));
        return float4(tela*pliegue,pow(1-saturate(_Fundido),3));
    }
    if(mat==11){
        clip(_Fundido-.002);
        float soporte=1-smoothstep(.015,.46,abs(i.perfil.x-.5));
        return float4(.004,.007,.01,soporte*_Fundido*.19);
    }
    if(mat==8) clip(_Masacre-.025);
    float2 p=i.mundo.xz-_Centro.xz;
    float y=i.mundo.y-_Centro.y;
    float m=_Masacre;
    float3 normal=normalize(cross(ddy(i.mundo),ddx(i.mundo)));
    if(dot(normal,_WorldSpaceCameraPos-i.mundo)<0)normal=-normal;
    float4 h=tex2D(_Huellas,p/float2(102.4,51.2)+.5);
    float3 losa=tex2D(_MainTex,abs(frac(p/22)*2-1)).rgb;
    float3 piedra=tex2D(_MainTex,(p+float2(.68,1)*y)*.235).rgb;
    float ruido=tex2D(_MainTex,p.yx*.061+float2(.006*_Hora,0)).g;
    float n=sin(p.x*.52+p.y*.19+sin(p.y*.6))+cos(p.y*.57-p.x*.12)+sin(p.x*.8+p.y*.3+_Hora*.12);
    float luz=saturate(.51+n*.18+ruido*.9);
    float3 ceniza=lerp(float3(.39,.52,.64),float3(.52,.44,.46),m);
    float desgaste=saturate(.32+.28*sin(p.x*.34-p.y*.68+n)+.16*cos(p.y*.51));
    float3 c=lerp(losa,piedra*.61,desgaste)*ceniza*(.46+luz*.98);
    if(_Tipo>1.5){

        float lambert=saturate(dot(normal,normalize(float3(-.6,.87,-.24))));
        float talla=.25+lambert*.91;
        float3 base=(.024+piedra*.69)*i.d.y;
        if(mat==1)base*=float3(1.66,1,.39);
        if(mat==4)base*=.08;
        c=base*talla*ceniza;
        if(mat==3)c=float3(.88,.48,.17)*(.9+.1*sin(_Hora*7+p.x));
        if(mat==6){
            // El reflejo de las placas separa el torso del interior negro.
            float borde=pow(1-saturate(dot(normal,normalize(_WorldSpaceCameraPos-i.mundo))),2);
            float arista=saturate(dot(normal,normalize(float3(.54,.83,.12))));
            c=float3(.014,.011,.014)*talla+float3(.14,.064,.048)*arista*arista
               +float3(.12,.046,.035)*borde;
        }
        if(mat==8){
            float borde=pow(1-saturate(dot(normal,normalize(_WorldSpaceCameraPos-i.mundo))),2);
            c=(.001+piedra*.022)*talla+float3(.009,.006,.006)*borde;
        }

        if(mat==13)c=(.008+piedra*.25)*float3(.81,.75,.65)*(.4+lambert);
        if(mat==14){
            float2 q=i.mundo.xz-_Suspension.xz;
            float2 giro=float2(.009*sin(_Hora*.87+_Suspension.w),.004*cos(_Hora*.87+_Suspension.w));
            q-=(_Suspension.y-i.mundo.y)*giro;
            float v=saturate(i.d.w);
            float pulsoVidrio=1.12+.085*sin(_Hora*2.4+_Suspension.w)+.035*sin(_Hora*6.1+_Suspension.w);
            float veta=tex2D(_MainTex,float2(q.x,v)*.41).g;
            float curva=saturate(1-abs(v-.47)*1.93);
            float centro=pow(curva,.62)*(.29+.71*pow(saturate(-normal.z),4));
            float llama=exp(-12*abs(q.x/.6-.052*sin(_Hora*3+v*6)))*curva;
            float3 ambar=lerp(float3(.125,.029,.004),float3(1.14,.44,.066),centro);
            c=(ambar*(.77+veta*2.5)+float3(.74,.58,.26)*llama)*pulsoVidrio;
        }
        if(_Suspension.w>0 && mat==1)c+=float3(.019,.012,.004)*talla;
        if(mat<6)c*=1-.39*h.a*(1-saturate(normal.y));
    }else{
        c*=1-h.r*.93;
        float b=h.b+(piedra.g-.06)*1.25;
        float corte=smoothstep(.105,.205,b)*smoothstep(.001,.09,h.b);
        // La fractura conserva su profundidad bajo el reflejo rojo.
        c*=1-h.a*(.47+.28*saturate(piedra.g*6));
        // La pared interior del labio lejano cae en sombra hacia el centro.
        float pared=tex2D(_Huellas,(p+float2(0,.24))/float2(102.4,51.2)+.5).b;
        float estrato=(1-smoothstep(.04,.7,pared))*(1-smoothstep(.25,.94,b));
        float3 interior=float3(.00022,.00027,.00048)+piedra*float3(.085,.088,.099)*estrato;
        float pulso=.87+.13*sin(_Hora*1.65+p.x*.65+p.y*.42);
        float brasa=smoothstep(.04,.9,h.b)*(.54+.46*luz);
        interior+=float3(.19,.009,.002)*brasa*m*pulso;
        c=lerp(c,interior,corte);
        c+=float3(.061,.004,.0015)*h.a*m*pulso*(1-.6*corte);
    }
    c+=h.g*float3(.125,.061,.019)*(.75+.24*sin(_Hora*4+p.x))*saturate(1.2-abs(y)*.39);
    float z=i.mundo.z-_Norte;
    float niebla=saturate((z+7+ruido*6)*.048);
    float techo=smoothstep(1,14,y);
    float3 fondo=lerp(float3(.045,.079,.096),float3(.067,.05,.054),m);
    float rayo=pow(saturate(.54+.46*sin(p.x*.38-y*.44+.12*sin(_Hora*.4)+ruido)),4);
    c=lerp(c,fondo*(.52+.52*rayo)*(1-.6*smoothstep(12,23,z)),niebla);
    c*=1-techo*.965;
    float altura=saturate(y*.29);
    c*=1-.21*altura;
    if(_Tipo>1.5 && mat<3) {
        float recorte=pow(1-saturate(dot(normal,normalize(_WorldSpaceCameraPos-i.mundo))),3);
        c+=recorte*float3(.012,.017,.02)*(1-techo);
    }
    c*=.38+.62*smoothstep(-19,-11,p.y);
    if(mat!=8 && mat!=6)c+=fondo*.115*rayo*luz;
    // Luz rasante y bruma rojiza propias de la bóveda.
    float expuesto=_Tipo>1.5?1:1-smoothstep(.015,.21,h.b);
    float aire=m*expuesto*(.52+.48*luz);
    c*=1+aire*float3(.14,-.025,-.036);
    c+=float3(.005,.00062,.00084)*aire*(.42+.58*saturate(normal.y));
    float alpha=pow(1-saturate(_Fundido),3);
    return float4(lerp(c,float3(.015,.019,.024),_Fundido),alpha);
 }
 ENDCG
 }
 }
}

