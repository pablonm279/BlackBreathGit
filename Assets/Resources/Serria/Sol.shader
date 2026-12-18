Shader "Hidden/Serria/Sol" {
 SubShader {
  Pass {
   Cull Off ZWrite Off ZTest Always
   Blend One One
   BlendOp Max
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   float4 _Proyeccion;
   struct V { float4 pos:SV_POSITION; float altura:TEXCOORD0; };
   V vert(float4 vertex:POSITION){
      float3 p=mul(unity_ObjectToWorld,vertex).xyz;
      float2 xy=(p.xz-p.y*_Proyeccion.xy-_Proyeccion.zw)/24;
      #if UNITY_UV_STARTS_AT_TOP
        xy.y=-xy.y;
      #endif
      V o;
      o.pos=float4(xy,.5,1);
      o.altura=(p.y+1)*.1;
      return o;
   }
   float4 frag(V i):SV_Target {return i.altura.xxxx;}
   ENDCG
  }
 }
}
