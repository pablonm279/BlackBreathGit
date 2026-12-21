Shader "UI/Aliento Estertor"
{
 Properties
 {
  [PerRendererData] _MainTex("Logo",2D)="white"{}
  _Rastro("Rastro", Float)=-1
 }
 SubShader
 {
  Tags {"Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="False"}
  Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode] Blend SrcAlpha OneMinusSrcAlpha
  Pass
  {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   #include "UnityUI.cginc"
   sampler2D _MainTex; float4 _MainTex_TexelSize; float _Rastro;
   struct In { float4 vertex:POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
   struct V { float4 vertex:SV_POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
   V vert(In i) { V o; o.vertex=UnityObjectToClipPos(i.vertex);o.color=i.color;o.uv=i.uv;return o; }
   float Lum(float3 c){return dot(c,float3(.2126,.7152,.0722));}
   float Hash(float2 p){return frac(52.9829189*frac(dot(p,float2(.06711056,.00583715))));}
   float Pore(float2 p)
   {
    float2 cell=floor(p),r=frac(p);r=r*r*(3-2*r);
    return lerp(lerp(Hash(cell),Hash(cell+float2(1,0)),r.x),lerp(Hash(cell+float2(0,1)),Hash(cell+1),r.x),r.y);
   }
   float4 frag(V i):SV_Target
   {
    float4 src=tex2D(_MainTex,i.uv);
    float2 d=_MainTex_TexelSize.xy * 2.8;
    float4 up=tex2D(_MainTex,i.uv+float2(0,d.y)),down=tex2D(_MainTex,i.uv-float2(0,d.y));
    float4 left=tex2D(_MainTex,i.uv-float2(d.x,0)),right=tex2D(_MainTex,i.uv+float2(d.x,0));
    float center=Lum(src.rgb);
    float4 around=float4(Lum(up.rgb),Lum(down.rgb),Lum(left.rgb),Lum(right.rgb));
    float mean=dot(around,float4(.25,.25,.25,.25));
    float core=smoothstep(.76,.99,min(src.a,min(min(up.a,down.a),min(left.a,right.a))));
    float bevel=clamp((around.x-around.y)*.58+(around.z-around.w)*.43,-.20,.20);
    float detail=clamp((center-mean)*.74,-.10,.10);
    float2 q=i.uv*float2(345,56);
    float stone=(Pore(q)-.5)*.058+(Pore(q*.32)-.5)*.056;
    float3 albedo=src.rgb*(1+stone*core)+core*(bevel*.60+detail);
    float seam=smoothstep(.009,.083,mean-center)*core;
    float band=saturate(1-abs((i.uv.x+(1-i.uv.y)*.055-_Rastro)*8.5));band=band*band*(3-2*band);
    float cool=smoothstep(-.12,.12,src.g-src.r);
    float under=(1-smoothstep(.28,.74,i.uv.y))*smoothstep(.025,.18,src.g-src.r)*core;
    float3 light=float3(.038,.40,.29)*band*(seam*(.30+.70*cool) + under*.36);
    return float4(saturate((albedo+light)*i.color.rgb),src.a*i.color.a);
   }
   ENDCG
  }
 }
}

