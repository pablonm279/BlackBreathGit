Shader "BlackBreath/SiluetasGlain"
{
 SubShader
 {
  Tags { "Queue"="Transparent-60" "RenderType"="Transparent" "DisableBatching"="True" }
  ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
  Pass
  {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct V { float4 pos:SV_POSITION; half4 color:COLOR; };
   half4 _Tinte;
   V vert(appdata_full i)
   {
    V o;
    o.pos=UnityObjectToClipPos(i.vertex);
    o.color=i.color;
    #ifndef UNITY_COLORSPACE_GAMMA
    o.color.rgb=GammaToLinearSpace(o.color.rgb);
    #endif
    o.color*=_Tinte;
    return o;
   }
   half4 frag(V i):SV_Target { return i.color; }
   ENDCG
  }
 }
}
