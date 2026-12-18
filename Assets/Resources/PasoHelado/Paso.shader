Shader "BlackBreath/PasoHelado"
{
 Properties
 {
  _MainTex ("Paso", 2D) = "white" {}
  _Sierra ("Sierra", 2D) = "black" {}
  _Cornisa ("Cornisa", 2D) = "black" {}
  _Rocas ("Rocas", 2D) = "black" {}
  _NieveOriginal ("Nieve de batalla", Float) = 0
  _Color ("Hora", Color) = (1,1,1,1)
  _Sitio ("Lugar", Float) = 0
  _Ojo ("Camara en reposo", Vector) = (0,0,-10,0)
  _Encuadre ("Marco", Vector) = (0,0,1,1)
 }
 SubShader
 {
  Tags { "RenderType"="Opaque" }
  Pass
  {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   sampler2D _MainTex, _Sierra, _Rocas, _Cornisa;
   float4 _MainTex_ST, _Color, _Ojo, _Encuadre;
   float _Sitio, _Prueba, _NieveOriginal;
   struct V {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float2 cerca:TEXCOORD1; float2 ladera:TEXCOORD2; float2 cumbres:TEXCOORD3;};
   // Interseccion del rayo con los planos anclados al paisaje.
   float2 plano(float3 ojo,float2 vertice,float distancia)
   {
    float k=(_Ojo.z*(1-distancia)-ojo.z)/max(.001,-ojo.z);
    return _Ojo.xy+(lerp(ojo.xy,vertice,k)-_Ojo.xy)/distancia;
   }
   V vert(appdata_base v)
   {
    V o;
    o.pos=UnityObjectToClipPos(v.vertex);
    float3 ojo=mul(unity_WorldToObject,float4(_WorldSpaceCameraPos,1)).xyz;
    o.uv=TRANSFORM_TEX(v.texcoord,_MainTex);
    o.cerca=(plano(ojo,v.vertex.xy,.64)-_Encuadre.xy)/_Encuadre.zw;
    o.cumbres=(plano(ojo,v.vertex.xy,3.15)+.5)*_MainTex_ST.xy+_MainTex_ST.zw;
    o.ladera=(plano(ojo,v.vertex.xy,1.38)+.5)*_MainTex_ST.xy+_MainTex_ST.zw;
    return o;
   }
   float hash(float2 p)
   {
    float3 a=frac(p.xyx*float3(.1031,.103,.0973));
    a+=dot(a,a.yzx+33.33);
    return frac((a.x+a.y)*a.z);
   }
   float nube(float2 p)
   {
    float2 a=floor(p),f=frac(p); f=f*f*(3-2*f);
    return lerp(lerp(hash(a),hash(a+float2(1,0)),f.x),lerp(hash(a+float2(0,1)),hash(a+1),f.x),f.y);
   }
   float copos(float2 p,float t,float tam)
   {
    p=p*float2(1.77,1)*tam+float2(t*4,t*2.1);
    float h=hash(floor(p));
    float2 q=frac(p)-float2(.22+.56*h,.5+.22*sin(t*2+h*30));
    q.x-=q.y*1.6;
    return (1-smoothstep(.008,.058,length(q*float2(1,.63))))*smoothstep(.55,.95,h);
   }
   half4 frag(V i):SV_Target
   {
    float2 suelo=i.uv;
    float t=_Time.y+_Prueba;
    // Altura del corte en cada ilustracion. Excluir los pixeles del borde pintado.
    float h=_Sitio==0?.630:_Sitio==1?.615:_Sitio==2?.641:_Sitio==3?.628:.634;
    // Kale'Tav: dejar nieve libre detras de la ultima fila. Mantener la cima
    // y el primer plano en su sitio al elevar el pie del santuario.
    bool santuario=_Sitio==1;
    float subida=santuario ? .069*smoothstep(.31,.67,suelo.y) : 0;
    float ajuste=subida*(1-saturate((suelo.y-.684)/.335));
    float y=suelo.y-h-ajuste;
    float2 uv=i.cumbres;
    uv.y=suelo.y-ajuste+clamp(uv.y-suelo.y,-.032,.032)*smoothstep(0,.14,y);
    // Dos muestras independientes: los neveros tapan la base de la cordillera.
    // La pendiente se queda fija en el mundo al pasar la camara.
    float2 orilla=float2(suelo.x*9,_Sitio*7+.43);
    float banco=.048*(nube(orilla)-.46)+.019*(nube(orilla*3.71)-.5)
               +.009*(nube(orilla*11.3)-.5);
    float altura=y-banco*(santuario?.56:1);
    float mezcla=santuario ? smoothstep(-.006,.013,altura) : smoothstep(-.009,.021,altura);
    // Comprimir el pie de las montanas de forma monotona dentro del solape.
    // El relieve nunca se refleja sobre la nieve.
    float cruce=sqrt(y*y+.000625);
    float margen=.007*(1-smoothstep(.015,.09,abs(y)));
    float2 valle=float2(uv.x,h+.5*(y+cruce)+margen);
    float2 pista=float2(suelo.x,h+.5*(y-cruce)-margen);
    // La llanura ya tiene continuidad con el suelo. Conservar sus lomas y el cielo abierto.
    if (_Sitio==3)
    {
     valle=lerp(suelo,uv,smoothstep(-.035,.084,y));
     pista=valle;
    }
    half3 c=tex2D(_MainTex,valle).rgb;
    half3 terreno=tex2D(_MainTex,pista).rgb;
    float2 p=suelo*float2(5,31)+float2(t*.46,t*.025);
    float rafaga=.65+.35*sin(t*1.16+sin(t*.71));
    float niebla=nube(p)*.66+nube(p*2.41+float2(t*.36,0))*.34;
    half3 hielo=half3(.63,.76,.94);
    if (y>-.065 && _Sitio!=3)
    {
     float2 l=i.ladera;
     l.y-=ajuste;
     float x=(_Sitio==0 || _Sitio==4)?1-l.x:l.x;
     half4 roca=tex2D(_Sierra,float2(x,.215+(l.y-.63)*3.35));
     float mascara=smoothstep(.625,.657,l.y)*(1-smoothstep(.78,.88,l.y));
     if(_Sitio==2) mascara*=.27;
     if(_Sitio==0) mascara*=1-smoothstep(.69,.81,l.x);
     if(_Sitio==1) mascara*=1-smoothstep(.54,.7,l.x);
     if(_Sitio==4) mascara*=1-smoothstep(.54,.73,l.x);
     c=lerp(c,roca.rgb,roca.a*mascara*.66);
     if(_Sitio==1)
     {
      float luz=smoothstep(.17,.4,c.r-c.b);
      c*=1+luz*(.31+.24*sin(7*t+uv.x*42)+.17*sin(13*t+uv.y*67));
     }
     if(_Sitio==4)
     {
      float aurora=smoothstep(.025,.16,c.g-c.r)*smoothstep(.73,.87,uv.y);
      c+=half3(.016,.22,.14)*aurora*(.55+.45*sin(uv.x*23+t*1.55+sin(uv.y*14+t)));
     }

    }
    // Banderin rasgado junto al camino y cintas del santuario, con el nudo fijo.
    if (_Sitio<1.5 && uv.y>.68)
    {
     float2 nudo=_Sitio<.5?float2(.926,.758):float2(.774,.855);
     float d=(nudo.x-uv.x)*10;
     if(d>0 && d<1)
     {
      float fase=t*5-d*9;
      float centro=nudo.y-d*.032+d*(.009*sin(fase)+.004*sin(fase*1.67));
      float ancho=.008*(1-.87*d);
      float borde=abs(uv.y-centro);
      float corte=1-smoothstep(ancho,ancho+.001,borde);
      half3 tela=half3(.19,.023,.041)*(.77+.35*sin(fase));
      c=lerp(c,tela,corte);
      c=lerp(c,half3(.039,.012,.023),corte*smoothstep(ancho*.55,ancho,borde));
     }
    }
    if (_Sitio==2 && uv.y>.67)
    {
     float cristal=smoothstep(.09,.27,c.b-c.r)*smoothstep(.21,.48,c.g);
     c+=half3(.03,.12,.18)*cristal*(.5+.5*sin(uv.x*43+t*1.7));
    }
    float cresta=1-smoothstep(.001,.024,abs(altura+.008));
    if (_Sitio!=3) terreno*=1+.23*cresta;
    c=lerp(terreno,c,mezcla);
    if (_NieveOriginal<.5)
    {
     float polvo=smoothstep(.49,.82,niebla)*rafaga;
     c=lerp(c,hielo,polvo*.12*(1-smoothstep(.49,.67,suelo.y)));
     c=lerp(c,hielo,(santuario?.055:.16)*niebla*(1-smoothstep(.01,.115,abs(altura))));
    }
    c*=.86+.14*smoothstep(.53,.69,suelo.y);
    float2 r=i.cerca;
    if(_Sitio==1 || _Sitio==3) r.x=1-r.x;
    float2 borde=float2(.5+(r.x-.5)*.88,r.y*1.78+.135);
    half4 piedra=tex2D(_Rocas,borde);
    c=lerp(c,piedra.rgb*.69,piedra.a*(1-smoothstep(.32,.42,r.y)));
    // El saliente comparte profundidad con las rocas. Espejado en el glaciar.
    if (_Sitio==1 || _Sitio==2)
    {
     float2 saliente=float2(1-r.x,1-r.y);
     float2 tam=_Sitio==2 ? float2(.30,.275) : float2(.265,.236);
     float2 st=saliente/tam+float2(.075,.13);
     half4 hieloRoca=tex2D(_Cornisa,float2(st.x,1-st.y));
     c=lerp(c,hieloRoca.rgb*.72,hieloRoca.a*(1-smoothstep(.96,1,max(st.x,st.y))));
    }
    if (_NieveOriginal<.5)
    {
     float nieve=copos(suelo,t,22)*.43+copos(i.ladera,t*.64,33)*.23;
     c=lerp(c,hielo,nieve);
    }
    return half4(c*_Color.rgb,1);
   }
   ENDCG
  }
 }
}

