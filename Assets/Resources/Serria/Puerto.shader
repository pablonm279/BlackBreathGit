Shader "BlackBreath/PuertoSerria" {
 Properties {
   _MainTex("Textura",2D)="white"{}
   _Roca("Roca",2D)="gray"{}
   _Oclusion("Alturas al sol",2D)="black"{}
   _Proyeccion("Proyección solar",Vector)=(1.21,1.42,-2,5)
   _Modo("Capa",Float)=0
   _Franja("Tarde, día o noche",Float)=0
   _Entrada("Acercamiento",Float)=0
   _Reloj("Tiempo",Float)=0
   _Z("Profundidad",Float)=1
   _Marca("Distrito",Float)=0
   _Escritura("Máscara",Float)=32
   _Prueba("Comparación",Float)=8
   _Delta("Trazo",Vector)=(0,0,0,0)
   _Intensidad("Oro",Float)=0
   _Obra("Construcción",Vector)=(0,0,0,0)
   _Centro("Origen",Vector)=(0,0,0,0)
 }
 SubShader {
 Tags {"RenderType"="Opaque"}
 Cull Off ZWrite [_Z] Blend SrcAlpha OneMinusSrcAlpha
 Stencil { Ref [_Marca] ReadMask 32 WriteMask [_Escritura] Comp [_Prueba] Pass Replace }
 Pass {
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex, _Roca;
 sampler2D _Oclusion;
 float4 _Proyeccion;
 float _Modo,_Reloj,_Franja,_Entrada;
 float3 _Centro;
 float4 _Obra;
 float2 _Delta; float _Intensidad;
 struct A {float4 vertex:POSITION;float3 normal:NORMAL;float4 color:COLOR;float2 uv:TEXCOORD0;};
 struct V {float4 pos:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float4 color:COLOR;float2 uv:TEXCOORD2;};
 V vert(A v) {
   V o;
   o.p=mul(unity_ObjectToWorld,v.vertex).xyz-_Centro;
   float brisa=.68+.21*sin(.93*_Reloj)+.11*sin(2.37*_Reloj+.6);
   if(_Modo==0 && v.color.a>.46 && v.color.a<.54){
      float ondulacion=sin(2.85*_Reloj-.72*o.p.x+.56*o.p.z);
      v.vertex.x+=.043*brisa*(.65+.35*ondulacion);
      v.vertex.y+=.016*brisa*ondulacion;
   }
   if((_Modo==0||_Modo==4) && v.color.a<.31){
      float t=v.uv.x;
      float fase=6.3*t-4.2*_Reloj+o.p.x*.72;
      float viento=.45+.63*brisa;
      float onda=(sin(fase)+.34*sin(fase*2.2+v.uv.y*1.7))*viento;
      v.vertex.z+=t*.127*onda;
      v.vertex.xy+=t*(v.color.a<.16 ? float2(.09+.084*onda,0) : float2(-.059*abs(onda),.092*onda));
      v.color.rgb*=.91+.29*cos(fase);
   }
   if(_Modo==2){
      float h=.037*sin(o.p.x*2+o.p.z*3+_Reloj*1.7)+.02*sin(o.p.z*4.9-_Reloj*2);
      v.vertex.y+=h; o.p.y+=h;
   }
   o.pos=UnityObjectToClipPos(v.vertex);
   if(_Modo==4)o.pos.xy+=_Delta*2*o.pos.w/_ScreenParams.xy;
   o.n=UnityObjectToWorldNormal(v.normal);o.color=v.color;o.uv=v.uv;
   return o;
 }
 float luma(float3 rgb){return dot(rgb,float3(.25,.63,.12));}
 float sombraSolar(float3 p){
   float2 uv=(p.xz-p.y*_Proyeccion.xy-_Proyeccion.zw)/48+.5;
   float altura=(p.y+1)*.1;
   float2 r=float2(.00079,.00034);
   float4 h=float4(tex2D(_Oclusion,uv+r).r,tex2D(_Oclusion,uv-r).r,
                   tex2D(_Oclusion,uv+float2(-r.y,r.x)).r,tex2D(_Oclusion,uv+float2(r.y,-r.x)).r);
   float borde=max(abs(uv.x-.5),abs(uv.y-.5));
   return dot(smoothstep(.007,.024,h-altura),.25.xxxx)*(1-smoothstep(.45,.498,borde));
 }
 float azarCielo(float2 p){
   float3 q=frac(p.xyx*float3(.1031,.103,.0973));
   q+=dot(q,q.yzx+33.33);
   return frac((q.x+q.y)*q.z);
 }
 float estrellas(float2 p,float escala){
   float2 id=floor(p/escala);
   float fase=azarCielo(id);
   float2 punto=float2(azarCielo(id+23),azarCielo(id-17));
   float radio=length(frac(p/escala)-.14-.72*punto)*escala;
   float intensidad=pow(fase,9)*(.78+.22*sin(62*fase+_Reloj*1.51));
   return intensidad*(1-smoothstep(.008,.083,radio)+.099*exp2(-95*radio*radio));
 }
 // Las dos variantes despejadas conservan la sierra de la panorámica original.
 float3 cieloSerria(float2 p,float2 pano,float3 costa,bool noche){
   float altura=saturate((p.y+.7)/12);
   float3 cielo=noche?lerp(float3(.055,.121,.21),float3(.003,.009,.055),sqrt(altura)):
                      lerp(float3(.483,.76,.962),float3(.013,.182,.584),pow(altura,.72));
   float2 astro=float2(noche?39.4:42.3,(noche?4.63:5.03)-2.57*_Entrada);
   float2 q=p-astro;
   // Compensar la perspectiva del plano del horizonte en la cámara de campaña.
   q.x+=.236*q.y;
   q.y*=1.06;
   float r=length(q);
   if(noche){
      float2 giro=float2(.8*p.x-.6*p.y,.6*p.x+.8*p.y);
      float estrellasFondo=estrellas(giro,1.47)+.34*estrellas(p+9.41,.984);
      cielo+=float3(.85,.936,1)*estrellasFondo*smoothstep(.35,4.1,p.y);
      cielo+=float3(.23,.37,.59)*(.46*exp2(-.041*r*r)+.84*exp2(-.32*r*r));
      float marcas=luma(tex2D(_Roca,.5+q*.231).rgb)+.29*luma(tex2D(_Roca,.5+q*.416).rgb);
      float3 luna=float3(.956,.95,.81)*(1-.19*smoothstep(.12,.48,marcas)-.105*smoothstep(.76,1.17,r));
      cielo=lerp(cielo,luna,1-smoothstep(1.12,1.23,r));
   }else{
      float halo=.127*exp2(-.006*r*r)+.172*exp2(-.064*r*r)+.278*exp2(-.65*r*r);
      float radios=pow(abs(cos(7*atan2(q.y,q.x+.0001))),17);
      cielo+=float3(1,.759,.286)*(halo+.119*radios*exp2(-.19*r*r));
      cielo=lerp(cielo,float3(1.09,1.04,.898),1-smoothstep(.923,1.044,r));
   }
   // Seguir la silueta de las cumbres sin arrastrar las nubes ni el sol pintado.
   float x=pano.x;
   float limite=max(.942-.786*x,.923-.282*abs(x-.215));
   limite=max(limite,max(.897-.281*abs(x-.553),.887-.368*abs(x-.662)));
   limite+=.0023*sin(209*x)+.00149*sin(657*x)+.00092*cos(1942*x);
   float cresta=1-smoothstep(limite-.0019,limite+.0019,pano.y);
   float piedra=min(luma(costa),.177);
   float3 monte=noche?float3(.009,.024,.068)+piedra*float3(.114,.234,.35):
                       float3(.078,.184,.267)+piedra*float3(1.18,1.39,1.52);
   return lerp(cielo,monte,cresta);
 }
 float4 frag(V i):SV_Target {
   bool dia=_Franja==1,noche=_Franja==2;
   if(_Modo==10){
     if(dia||noche)return 0;
     // Perfil del contraluz del bosque, abierto en bandas de bruma marina.
     float fase=floor(i.uv.x)*2.21;
     float2 q=float2(frac(i.uv.x),i.uv.y)*2-1;
     q.x+=.056*sin(_Reloj*.38+fase+q.y*.67);
     float haz=saturate(1-dot(q,q));
     float banda=exp2(-5.5*q.x*q.x)*(.78+.22*sin(q.x*15+fase+_Reloj*.39));
     float sal=luma(tex2D(_Roca,i.p.xy*.125-float2(.054,.009)*_Reloj).rgb);
     float paso=.78+.17*sin(_Reloj*.47+fase)+.05*sin(_Reloj*.91+fase);
     return float4(i.color.rgb,i.color.a*haz*banda*paso*(.82+sal));
   }
   float2 p=i.p.xz;
   float3 n=normalize(i.n);
   float3 sol=normalize(float3(_Proyeccion.x,1,_Proyeccion.y));
   float sombraSol=(_Modo==6||_Modo==9||_Modo==3||_Modo==4)?0:sombraSolar(i.p);
   float3 luz=float3(.48,.51,.59)*(1-.19*sombraSol)
             +float3(1.89,1.12,.49)*saturate(dot(n,sol))*(1-.96*sombraSol);
   float directo=saturate(dot(n,sol))*(1-.93*sombraSol);
   if(dia)luz=float3(1.07,1.21,1.34)*(1-.33*sombraSol)+float3(2.63,2.47,2.12)*directo;
   if(noche)luz=float3(.155,.235,.434)*(1-.21*sombraSol)+float3(.29,.48,.82)*directo;
   float3 vista=normalize(_WorldSpaceCameraPos-i.p-_Centro);
   float filo=pow(saturate(1-abs(dot(n,vista))),3)*(1-sombraSol)*saturate(dot(n,sol)*1.85);
   float3 c=i.color.rgb;
   float a=1;
   if(_Modo==1){
     float r=luma(tex2D(_Roca,p*.25+i.p.y*.21).rgb);
     float g=luma(tex2D(_MainTex,p*.16).rgb);
     float f=luma(tex2D(_MainTex,p*.84).rgb);
     float roca=saturate((.94-n.y)*5+(.08-g)*3+smoothstep(.0,.85,-i.p.y));
     float polvo=luma(tex2D(_Roca,p*1.25).rgb);
     c=lerp(c*(.18+g*.75+f*.64),float3(.12,.13,.135)*(.29+2.7*r),roca);
     float arena=(1-smoothstep(-.48,-.16,i.p.y))*smoothstep(.54,.96,n.y);
     c=lerp(c,float3(.29,.212,.136)*(.55+g+f*.62)*(.6+.4*smoothstep(-.69,-.5,i.p.y)),arena);
     float moteado=.65+polvo*.85+smoothstep(.2,.48,polvo)*.15;
     c*=moteado*i.color.a;
     c*=luz*(.85+.19*sin(p.x*.75+p.y*.5+g));
     if(dia)c*=float3(.95,1.19,1.07);
     else c+=float3(.102,.037,.009)*saturate(1-length((p-float2(-2.5,-.53))*float2(.8,1.55)));
   }
   else if(_Modo==2){
     float t=_Reloj;
     float2 q=p*float2(.24,.91);
     float cresta=sin(p.y*14+p.x*.76+t*2.3+sin(2*p.x+t));
     float ola=luma(tex2D(_Roca,q+float2(.025,-.079)*t).rgb);
     float grano=luma(tex2D(_Roca,q*2.81-float2(.074,-.134)*t).rgb);
     float3 dir=normalize(i.p+_Centro-_WorldSpaceCameraPos);
     float reflejo=pow(saturate(1-abs(dir.x-.55+.018*cresta+.026*(grano-ola))*5.5),6);
     float pico=smoothstep(.29,.69,grano+ola+.064*cresta);
     float costa=i.color.r;
     c=lerp(float3(.009,.033,.049),float3(.042,.105,.13),saturate(ola+grano*.5+.04*cresta));
     c+=float3(.012,.069,.057)*(1-smoothstep(.0,3.7,costa))*(.53+ola);
     if(dia){
        c=lerp(float3(.023,.179,.28),float3(.105,.431,.561),saturate(ola+grano*.7+.081*cresta));
        c+=float3(.021,.186,.119)*(1-smoothstep(0,3.5,costa))*(.76+ola);
        c+=float3(1,.98,.82)*(.064+reflejo)*(.059+1.47*pico);
     }else if(noche){
        reflejo=pow(saturate(1-abs(dir.x-.463+.024*cresta+.044*(grano-ola))*6.7),5);
        c=lerp(float3(.003,.013,.049),float3(.027,.093,.177),saturate(ola+grano*.5+.037*cresta));
        c+=float3(.56,.794,1)*reflejo*(.096+1.71*pico);
     }else c+=float3(1,.55,.19)*reflejo*(.094+1.06*pico);
     c*=1-.54*sombraSol;
     // Dos líneas de rompiente y la estela circular de los pilotes.
     float ruido=luma(tex2D(_Roca,p*float2(1.7,2.18)+float2(t*.11,.03*t)).rgb);
     float vaiven=.18*sin(t*1.53+p.y*1.74)+.087*sin(3*p.y-.6*t);
     float orilla=costa+vaiven+.44*(ruido-grano)-.69*smoothstep(-.42,2,p.y);
     float espuma=1-smoothstep(.03,.36,abs(orilla-.135));
     espuma+=.58*(1-smoothstep(.0,.129,abs(orilla-.64-.16*sin(t+p.y))));
     espuma*=1-smoothstep(21,28,p.y);
     float2 dique=p-float2(6.44,-2.95);
     float poste=clamp(round(dique.x/.618),0,8);
     float2 local=dique-float2(.618,.126)*poste;
     float distancia=length(float2(local.x,abs(local.y)-.46));
     espuma+=.72*(1-smoothstep(.024,.142,abs(distancia-.153-.042*cresta)));
     float3 blanco=noche?float3(.114,.27,.379):dia?float3(.806,.962,.985):float3(.55,.68,.67);
     c=lerp(c,blanco,saturate(espuma*(.31+ruido+ola)*smoothstep(.041,.32,ruido+grano)));
     float luzMuelle=abs(dique.x-4.94+.14*cresta+.13*(ola-grano));
     if(!dia)c+=float3(.84,.32,.068)*(1-smoothstep(.035,.42,luzMuelle))*(1-smoothstep(.12,3.2,abs(dique.y-.42)))*(.09+pico);
     if(noche){
        float x=dique.x+.12*cresta+.18*(ola-grano);
        float linterna=abs(x-.14-2.472*clamp(round((x-.14)/2.472),0,2));
        float muelle=(1-smoothstep(.0,.417,linterna))*(1-smoothstep(.0,3.17,abs(dique.y-.12)));
        float faro=(1-smoothstep(.0,1.27,abs(p.x-15.89+.23*cresta)))*smoothstep(7,18,p.y)*(1-smoothstep(17,21,p.y));
        c+=float3(1,.41,.096)*(muelle+faro)*(.069+.41*pico+.26*grano);
     }else if(!dia)c+=float3(.48,.25,.099)*reflejo*(.1+.47*pico)*smoothstep(18,49,p.y);
     a=1;
   }
   else if(_Modo==3){
     // Solo la franja de cielo y montañas, al fondo del terreno.
     float2 pano=float2(abs(1-frac(i.uv.x*.5+.5)*2),i.uv.y);
     // Extender el último tramo de nubes sin repetir el disco solar en 21:9.
     float borde=smoothstep(.965,.999,i.uv.x);
     float3 cielo=tex2D(_MainTex,float2(min(pano.x,.999),pano.y)).rgb;
     if(dia||noche)return float4(cieloSerria(i.p.xy,pano,cielo,noche),1);
     if(i.uv.x>.965){
         float2 nubes=float2(.83-(i.uv.x-.965)*.87,pano.y);
         float3 lateral=tex2Dlod(_MainTex,float4(nubes,0,0)).rgb;
         float3 media=tex2Dlod(_MainTex,float4(nubes,0,5)).rgb;
         float3 luzBorde=tex2Dlod(_MainTex,float4(.995,pano.y,0,3)).rgb;
         cielo=lerp(cielo,luzBorde*.73+lateral*.27+(lateral-media)*.49,borde);
     }
     c=lerp(luma(cielo).xxx,cielo,.73)*float3(.83,.757,.765);
     float2 delta=float2((pano.x-.912)*2.5,pano.y-.91);
     c+=float3(.19,.088,.031)*exp2(-55*dot(delta,delta));
     return float4(c,1);
   }
   else if(_Modo==4)return float4(1,.58,.123,_Intensidad);
   else if(_Modo==5){
     float3 suelo=tex2D(_MainTex,float2(i.uv.x,i.uv.y)).rgb;
     float huella=1-smoothstep(.014,.065,abs(abs(i.uv.y-.5)-.184));
     float desgaste=luma(tex2D(_Roca,p*1.66).rgb);
     float borde=i.color.r+.17*(i.color.b-.5)+.52*(desgaste-.15)+.049*sin(12*p.x+8*p.y);
     c=suelo*float3(.55,.44,.331)*(.8+.33*i.color.b-.4*huella+.37*desgaste);
     c*=lerp(float3(1,.99,1),float3(.35,.407,.53),sombraSol);
     if(dia)c*=float3(1.58,1.81,2.05);
     if(noche)c*=float3(.29,.47,.97);
     a=i.color.a*smoothstep(.025,.454,borde);
   }
   else if(_Modo==6){
     float halo=pow(saturate(1-length(i.uv*2-1)),2);
     a=i.color.a*halo;
     if(c.r>.6){
        a*=.85+.13*sin(_Reloj*13+p.x*3);
        if(dia)a*=.024;
        if(noche)a*=.85;
     }
   }
   else if(_Modo==7 || _Modo==8){
     // Muestras de sillería y tejas del arte regional sobre fachadas y cubiertas.
     float2 coord=abs(1-frac(i.uv*.5)*2);
     float2 cara=abs(n.y)>.82?p:float2(abs(n.x)>.71?p.y:p.x,i.p.y);
     float piedra=luma(tex2D(_Roca,cara*1.5).rgb);
     float2 uv=_Modo==7 ? float2(.149,.183)+coord*float2(.128,.057)
                         : float2(.391,.741)+coord*float2(.199,.049);
     float3 tex=tex2Dlod(_MainTex,float4(uv,0,clamp(log2(max(.01,length(fwidth(i.uv)*float2(230,72)))),0,3))).rgb;
     if(_Modo==7){
        // Hiladas trabadas de altura constante, con cantos iluminados por el ocaso.
        float2 bloques=cara*float2(6.7,14.5);
        float fila=floor(bloques.y);
        bloques.x+=.5*fila+.32*sin(fila*8.13);
        float2 local=frac(bloques);
        float2 borde=abs(local-.5);
        float detalle=1-smoothstep(.32,1.15,max(fwidth(cara.x)*6.7,fwidth(cara.y)*14.5));
        float junta=smoothstep(.365,.50,max(borde.y,borde.x*.94));
        float bisel=smoothstep(.66,.89,local.y)*(1-junta);
        float variacion=frac(sin(dot(floor(bloques),float2(37.1,7.5)))*132.8);
        float mezcla=luma(tex)*.21+.17+piedra*.54;
        c*=float3(.92,.843,.749)*mezcla*lerp(.87,(1-.39*junta+.25*bisel)*(.8+.32*variacion),detalle);
        float humedad=(1-smoothstep(.05,.57,i.p.y+.19*piedra))*saturate(.83+2*piedra);
        c*=lerp(float3(1,1,1),float3(.65,.76,.72),humedad);
     }else{
        float2 escama=i.uv*float2(11,8.5);
        escama.x+=.5*floor(escama.y);
        float2 celda=frac(escama);
        float hilera=celda.y-.14*abs(celda.x-.5);
        float tejas=.72+.32*smoothstep(.02,.2,hilera)-.29*smoothstep(.23,.99,hilera);
        tejas-=.16*smoothstep(.39,.5,abs(celda.x-.5));
        tejas=lerp(tejas,.84,smoothstep(.38,1.1,fwidth(i.uv.y)*8.5));
        c*=float3(1.05,.84,.69)*(.084+.58*luma(tex)+.27*piedra)*tejas;
     }
     c*=luz;
     c+=filo*(noche?float3(.063,.126,.252):float3(.28,.142,.04))*(_Modo==8?1:.39);
     if(_Modo==8)c+=(noche?float3(.093,.16,.345):float3(.125,.065,.016))*pow(saturate(dot(n,normalize(vista+sol))),14)*(1-sombraSol)*(.31+piedra);
     c*=.43+.57*smoothstep(.0,1.26,i.p.y);
     c*=.86+.24*sin(4*i.p.x+i.p.z*.72+.52*sin(8*i.p.y));
     if(!dia && _Modo==7) c+=float3(.24,.075,.014)*saturate(1-length(float2(abs(i.p.x+2.5)-.75,i.p.y-.78))/.62)*saturate(1-abs(i.p.z+.44));
   }
   else if(_Modo==0){
     float2 cara=float2(abs(n.x)>.71?p.y:p.x,i.p.y);
     float veta=luma(tex2D(_Roca,cara*float2(1.2,5)+p*.29).rgb);
     if(i.color.a<.31)c*=float3(1.23,1.04,.91)*(.74+veta);
     else if(i.color.a<.7){
         float2 rama=float2(p.x+.53*p.y,i.p.y-.29*p.y);
         float hojas=luma(tex2D(_Roca,rama*1.36).rgb);
         float claros=luma(tex2D(_Roca,rama*3.57).rgb);
         clip(hojas+claros-.126);
         float follaje=smoothstep(.09,.45,hojas+claros);
         float brote=smoothstep(.11,.39,claros);
         float sombra=1-.32*smoothstep(.31,.92,-n.y);
         c*=lerp(luz,float3(.51,.55,.54),.36)*(.41+.91*follaje)*sombra;
         c+=float3(.118,.068,.017)*brote*brote*saturate(.28+.42*n.y+.45*n.x)*(1-.87*sombraSol);
     }else if(i.color.a<.77){
         c*=float3(.57,.56,.56)+float3(.51,.32,.15)*abs(dot(n,sol));
     }else if(i.color.a<.9){
         float costura=smoothstep(.0,.13,abs(frac(i.uv.x*3)-.5));
         c*=luz*(.56+.63*veta)*(.82+.18*costura);
     }else if(i.color.a<.975){
         float2 vetaRoca=float2(p.x+.46*p.y,i.p.y+.34*p.x);
         float fractura=luma(tex2D(_Roca,vetaRoca*float2(.76,1.52)).rgb);
         float capa=luma(tex2D(_Roca,vetaRoca*float2(2.61,4.7)).rgb);
         c*=luz*float3(.82,.95,1.07)*(.39+fractura*1.58+capa*.76)*smoothstep(-1.1,.12,i.p.y);
     }else{
         float metal=saturate((c.g-c.r)*11)*smoothstep(.053,.102,c.g);
         c*=luz*(.52+1.05*veta);
         c+=float3(1,.58,.22)*filo*(.041+.355*metal);
         c+=float3(.89,.486,.166)*metal*pow(saturate(dot(n,normalize(vista+sol))),22)*(1-sombraSol);
     }
   }
   else if(_Modo==9 && dia)c=lerp(c,float3(.27,.168,.074),.82);
   if(noche && (_Modo==0||_Modo==1||_Modo==5||_Modo==7||_Modo==8)){
      // Plata en el contorno de los tejados, luz ámbar en la puerta y los faroles.
      float arco=length((p-float2(-2.5,-.7))*float2(.66,.84));
      float bienvenida=saturate(1-arco*.65)*saturate(1-abs(i.p.y-.57)*.82);
      float almenara=saturate(1-length(i.p-float3(15.8,5.96,20.05))*.526);
      c*=float3(.67,.784,1.013);
      c+=float3(.106,.039,.008)*bienvenida+float3(.22,.073,.012)*almenara;
      if(_Modo==8)c+=float3(.009,.028,.067)*saturate(n.y)*(1-.76*sombraSol);
   }
   float bruma=smoothstep(5,39,i.p.z);
   if(_Modo!=6 && _Modo!=9){
      float angulo=abs(i.p.x+2.5);
      float debajo=1-smoothstep(.18,1.26,i.p.y);
      float portal=(1-smoothstep(.38,.8,angulo))*smoothstep(-.48,.46,i.p.z)*(1-smoothstep(.8,2.0,i.p.z));
      c*=1-.81*debajo*portal;
      c*=.90+.10*saturate(n.y+.1);
   }
   float3 fondo=lerp(float3(.094,.114,.148),float3(.222,.176,.172),smoothstep(17,45,i.p.z));
   if(_Modo==2) fondo+=float3(.16,.093,.057)*smoothstep(.22,.67,normalize(i.p+_Centro-_WorldSpaceCameraPos).x);
   if(dia)fondo=lerp(float3(.186,.38,.508),float3(.472,.723,.894),smoothstep(15,48,i.p.z));
   if(noche)fondo=lerp(float3(.009,.028,.085),float3(.049,.107,.197),smoothstep(18,53,i.p.z));
   if(noche && _Modo==9)bruma*=.18;
   float3 finalRGB=lerp(c,fondo,bruma*(_Modo==2?.62:.85));
   if(_Obra.w<0){
      clip(_Obra.x-i.p.y);
      finalRGB+=float3(.062,.029,.006);
   }else if(_Obra.w>0){
      float altura=(i.p.y-_Obra.x)*_Obra.y;
      float d=abs(altura-_Obra.z);
      float destello=.075+.52*exp2(-75*d*d)+.47*exp2(-1900*d*d);
      finalRGB+=float3(1,.49,.113)*destello*_Obra.w;
   }
   return float4(finalRGB,a);
 }
 ENDCG
 }
 }
}
