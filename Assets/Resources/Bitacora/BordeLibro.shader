Shader "UI/Bitacora/BordeLibro"
{
    Properties
    {
        [PerRendererData] _MainTex ("Libro", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Cull Off
        ZWrite Off
        Lighting Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct Entrada
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            struct Salida
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            sampler2D _MainTex;

            Salida vert(Entrada v)
            {
                Salida o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            fixed4 frag(Salida i) : SV_Target
            {
                // La ilustración tiene márgenes oscuros. Se funden con el fondo de campaña.
                float2 margen = abs(i.uv - float2(0.5, 0.481));
                float2 borde = float2(0.443, 0.46);
                float radio = 0.018;
                float2 esquina = margen - borde + radio;
                float distancia = length(max(esquina, 0.0)) - radio;
                float opacidad = 1.0 - smoothstep(0.0, 0.008, distancia);
                fixed4 color = tex2D(_MainTex, i.uv) * i.color;
                color.a *= opacidad;
                return color;
            }
            ENDCG
        }
    }
}

