Shader "Campania/Nedukazal/Derrumbe"
{
    Properties { _MainTex("Losas",2D)="white"{} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float4 datos:TEXCOORD1; };
            V vert(appdata_full a)
            {
                V o;
                o.pos = UnityObjectToClipPos(a.vertex);
                o.uv = a.texcoord.xy;
                o.datos = a.texcoord1;
                return o;
            }
            float4 frag(V i):SV_Target
            {
                float r = dot(i.uv, i.uv);
                float alpha = i.datos.y;
                if (i.datos.x < -.5)
                    return float4(.002, .003, .006, alpha * (1 - smoothstep(.09, 1, r)));
                if (i.datos.x > .5)
                    return float4(.30, .35, .38, alpha * (1 - smoothstep(.03, .94, r)));
                // Dos escalas de la losa de la bóveda erosionan el contorno a medida que se abre.
                float2 q = i.uv * (.13 + i.datos.w * .08) + i.datos.z;
                float veta = tex2D(_MainTex, q).r + tex2D(_MainTex, q.yx * 2.7 + i.datos.w * .12).g;
                float densidad = saturate(.23 + veta * 3.8);
                float borde = 1 - smoothstep(.01, .6 + .4 * densidad, r);
                return float4(lerp(float3(.14,.19,.23), float3(.36,.41,.43), densidad), alpha * densidad * borde);
            }
            ENDCG
        }
    }
}
