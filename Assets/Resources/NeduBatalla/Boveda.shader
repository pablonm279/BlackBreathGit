Shader "BlackBreath/Nedukazal"
{
 Properties
 {
  _MainTex ("Galeria", 2D) = "white" {}
  _Restos ("Restos", 2D) = "black" {}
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
   sampler2D _MainTex, _Restos;
   float4 _MainTex_ST, _Color, _Ojo, _Encuadre;
   float _Sitio, _Prueba;
   struct V {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float2 cerca:TEXCOORD1; float2 lejos:TEXCOORD2;};
   // Interseccion del rayo con dos planos anclados al paisaje.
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
    o.lejos=(plano(ojo,v.vertex.xy,.81)+.5)*_MainTex_ST.xy+_MainTex_ST.zw;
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
   half3 pieza(half3 c, float2 q, float2 origen, float2 tam, half luz)
   {
    float borde=max(abs(q.x-.5),abs(q.y-.5));
    half4 a=tex2D(_Restos,origen+saturate(q)*tam);
    return lerp(c,a.rgb*luz,a.a*(1-smoothstep(.48,.5,borde)));
   }
   float motas(float2 p,float t,float escala)
   {
    float2 z=p*float2(1.77,1)*escala-float2(.16,.55)*t;
    float h=hash(floor(z));
    float2 d=frac(z)-float2(.5+.25*sin(t*1.5+25*h),.24+.53*h);
    return smoothstep(.73,.97,h)*(1-smoothstep(.005,.046,length(d)))*(.6+.4*sin(t*3+h*47));
   }

   float halo(float2 p,float2 centro)
   {
    float2 d=(p-centro)*float2(36,63);
    return exp2(-dot(d,d));
   }
   // Tinta en el lado oscuro del relieve y un filo fino en la cara iluminada.
   // Se calcula en el espacio de la ilustracion para que siga el paralaje.
   float4 _MainTex_TexelSize;
   half3 grabado(float2 p, half3 c)
   {
    float2 d=_MainTex_TexelSize.xy*1.65;
    float2 a=float2(d.x,d.y*.68);
    float2 b=float2(-d.x*.68,d.y);
    float4 vecinos=float4(tex2D(_MainTex,p+a).g,tex2D(_MainTex,p-a).g,
                           tex2D(_MainTex,p+b).g,tex2D(_MainTex,p-b).g);
    float media=dot(vecinos,float4(.25,.25,.25,.25));
    float relieve=(c.g-media)/max(.007,media);
    float cerca=1-smoothstep(.55,.80,p.y);
    float peso=.24+.76*cerca;
    float linea=smoothstep(.11,.45,-relieve);
    float filo=smoothstep(.17,.65,relieve);
    // Pequeños grupos de rayas en los quiebres de las losas.
    float2 px=p*_MainTex_TexelSize.zw;
    float fase=px.x-.76*px.y;
    float trazo=1-smoothstep(.06,.26,abs(frac(fase*.172)-.5));
    float rayado=trazo*smoothstep(.48,.77,nube(px*float2(.041,.094)))
                 *smoothstep(.025,.23,-relieve)*saturate(1.5-fwidth(fase)*.48);
    float tono=1+.16*clamp((c.g-.014)/.012,-1,1);
    half3 tallado=c*tono*(1-.53*linea-.28*rayado);
    tallado+=half3(.013,.012,.011)*filo;
    return lerp(c,tallado,peso);
   }
   half4 frag(V i):SV_Target
   {
    float t=_Time.y+_Prueba;
    float2 l=i.lejos;
    float2 p=i.uv+(i.uv-l)*1.28*smoothstep(.61,.72,i.uv.y);
    half3 c=tex2D(_MainTex,p).rgb;
    c=grabado(p,c);
    // Luz rasante sobre las losas. La galeria queda en penumbra.
    c*=1.14+.54*(1-smoothstep(.49,.65,p.y));
    float ruido=nube(l*float2(8,29)-t*float2(.14,.018))*.65+
                nube(l*float2(17,49)-t*float2(.27,.025))*.35;
    float velo=1-smoothstep(.012,.13,abs(l.y-.693));
    c=lerp(c,half3(.046,.077,.104),velo*ruido*ruido*.40);
    float luz=.78+.13*sin(t*5)+.09*sin(t*13);
    if(_Sitio==0 || _Sitio==4)
    {
     float lampara=_Sitio==0?halo(p,float2(.282,.67)):
       halo(p,float2(.656,.664))+halo(p,float2(.840,.664));
     c+=half3(.039,.017,.004)*lampara*luz;
    }
    if(_Sitio==1)
    {
     float rojo=saturate((c.r-c.g)*62);
     c.r+=rojo*(.009+.007*sin(2*t+p.x*32));
    }
    // Unos fragmentos de losa en primer plano, a oscuras.
    float2 r=i.cerca;
    if(_Sitio==2 || _Sitio==4) r.x=1-r.x;
    if(r.y<.22)
    {
     half3 roca=pieza(half3(0,0,0),(r+float2(.15,.124))/float2(.254,.186),
         float2(0,.55),float2(.5,.45),1);
     float peso=smoothstep(.0005,.004,roca.g);
     c=lerp(c,half3(.034,.053,.071)*roca.g+half3(.001,.002,.003),peso);
    }
    float polvo=motas(l,-t*.35,18)*.65+motas(r,-t*.19,11)*.35;
    c+=half3(.081,.10,.12)*polvo*(.22+.78*smoothstep(.42,.69,p.y));
    return half4(c*_Color.rgb,1);
   }
   ENDCG
  }
 }
}
