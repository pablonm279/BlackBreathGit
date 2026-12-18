Shader "BlackBreath/AtardecerMenu"
{
 Properties {
  [PerRendererData] _MainTex ("Imagen", 2D) = "white" {}
  _Noise ("Ruido", 2D) = "gray" {}
  _Modo ("Capa", Float) = 0
 }
 SubShader {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="True" }
  Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
  Blend SrcAlpha OneMinusSrcAlpha
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
   v2f vert(float4 p:POSITION,float2 uv:TEXCOORD0,half4 c:COLOR) {
    v2f o; o.pos=UnityObjectToClipPos(p); o.uv=uv; o.color=c; return o;
   }
   sampler2D _MainTex, _Noise;
   float _Modo, _Reloj, _Fuerza;
   float4 _Clima, _Luz;
   float ruido(float2 p) {
    float2 f=frac(p);
    return tex2D(_Noise,(floor(p)+f*f*(3-2*f)+.5)/128).r;
   }
   float vapor(float2 p) {
    return .56*ruido(p)+.28*ruido(p*2.17+13)+.16*ruido(p*4.53+41);
   }
   float halo(float2 p) { return exp2(-dot(p,p)); }
   half4 frag(v2f i):SV_Target {
    float2 uv=i.uv;
    float t=_Reloj;
    if (_Modo<.5) {
     // Valle. El polvo sigue la diagonal de la fila de carros.
     float2 p=uv*float2(8,22);
     float bruma=vapor(p+float2(-t*.105,3))+.48*vapor(p*1.6+float2(t*.16,7))-.49;
     float niebla=saturate(bruma)*halo((uv-float2(.51,.563))*float2(3.9,16))*_Clima.x;
     float2 senda=uv-float2(.60,.195);
     senda.y-=senda.x*.54;
     float polvo=halo(senda*float2(14,43))*vapor(p*3-float2(.6,.24)*t)*_Clima.y;
     float2 sol=uv-float2(.715,.704);
     float r=(sol.x-.58*sol.y)/max(.14,.4-sol.y);
     float rayos=ruido(float2(r*9+t*.056,1))*.65+ruido(float2(r*25-t*.075,4))*.35;
     float luz=(halo(sol*float2(5,11))*.21+halo((sol+float2(.09,.14))*float2(5,5))*rayos*rayos*.26)
        *smoothstep(.32,.66,uv.y)*_Luz.x*(.87+.13*sin(t*.42));
     float sombra=_Clima.z*halo(float2((uv.x-_Clima.w)*3.3,(uv.y-.44)*5))*.27;
     float a=niebla*.30+polvo*.41+luz+sombra;
     float3 rgb=(float3(.51,.62,.62)*niebla*.30+float3(.66,.39,.16)*polvo*.41+float3(1,.42,.115)*luz)/max(.0001,a);
     return half4(rgb,saturate(a)*i.color.a);
    }
    if (_Modo<1.5) {
     // El Aliento nace bajo las raíces. La ondulación se estrecha hacia el camino.
     float y=uv.y;
     float x=uv.x-.5;
     float lateral=smoothstep(.20,.46,abs(x));
     float borde=1-smoothstep(.08,.40+.51*lateral,y);
     float2 q=float2(x*(15+7*y),y*2.6-t*.22);
     float n=vapor(q+float2(12,t*.09));
     float2 giro=q+float2(n*2.2,1.9*n+.27*sin(19*x+t*.41));
     float v=vapor(giro*1.6+float2(32,-t*.13));
     float fibra=vapor(giro*float2(5,3)+float2(v*3,-t*.32));
     float velo=smoothstep(.28,.78,v*.55+n*.3+fibra*.32);
     float tinta=smoothstep(.53,.72,fibra*.5+v*.5);
     float3 c=lerp(float3(.002,.29,.225)*velo,float3(.001,.005,.006),tinta);
     return half4(c,borde*velo*(.26+.53*lateral)*_Fuerza*i.color.a);
    }
    if (_Modo<2.5) {
     float2 d=float2(sin(8*uv.y+t*.17),sin(12*uv.x+t*.128));
     half4 nube=tex2D(_MainTex,uv+d*uv*(1-uv)*float2(.022,.014)*_Fuerza)*i.color;
     nube.rgb+=float3(.33,.42,.51)*_Luz.y*halo((uv-float2(.42,.87))*float2(5,8));
     return nube;
    }
    if (_Modo<3.5) {
     half4 logo=tex2D(_MainTex,uv)*i.color;
     float reflejo=exp2(-abs(uv.x+.18*uv.y-fmod(t+1,19)*.39+.37)*24);
     logo.rgb*=1+_Fuerza*(reflejo*.68+.044*sin(t*1.1));
     logo.a*=lerp(1,smoothstep(0,1.8,t),_Fuerza);
     return logo;
    }
    float2 centro=(uv-.5)*2;
    float a=halo(centro*2.1)*(1-smoothstep(.7,1,length(centro)));
    if (_Modo>4.5) {
     float2 p=abs(centro);
     float diamante=abs(abs(p.x-.73)*4+p.y-.15);
     a+=2*(1-smoothstep(.02,.085,diamante));
     float2 celda=float2(p.x*11,uv.y+_Reloj*.55);
     float2 chispa=frac(celda+float2(.3,sin(floor(celda.x)*81)))-.5;
     a+=halo(chispa*float2(8,25))*smoothstep(.31,.65,p.x)*(1-smoothstep(.55,.93,p.y));
    }
    return half4(i.color.rgb,saturate(i.color.a*a));
   }
   ENDCG
  }
 }
}
