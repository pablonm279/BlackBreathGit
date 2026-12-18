// Silueta de los objetos que deben verse por encima de la niebla de guerra
// (marcadores de nodos). La niebla lee esta mascara y no se aplica sobre ella.
Shader "Hidden/GDD/Campania/NieblaGuerraMascara"
{
    Properties
    {
        _MainTex ("Silueta", 2D) = "white" {}
    }

    SubShader
    {
        Cull Off
        ZWrite Off
        ZTest Always
        BlendOp Max
        Blend One One

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "UnityCG.cginc"

            sampler2D _MainTex;
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            float4 _MascaraNieblaTexel;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            v2f vert(appdata_base entrada)
            {
                v2f salida;
                salida.pos = UnityObjectToClipPos(entrada.vertex);
                salida.uv = entrada.texcoord.xy;
                return salida;
            }

            fixed4 frag(v2f entrada) : SV_Target
            {
                // Lo que quede detras de un arbol o del relieve sigue bajo la niebla.
                float2 uvPantalla = entrada.pos.xy * _MascaraNieblaTexel.xy;
                float escena = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, uvPantalla));
                float propia = LinearEyeDepth(entrada.pos.z);
                float visible = step(propia - 0.25, escena);
                float cobertura = tex2D(_MainTex, entrada.uv).a * visible;
                return fixed4(cobertura, 0, 0, cobertura);
            }
            ENDCG
        }

        // La silueta de roca usa el canal verde y la intensidad del hover, el azul.
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            float4 _MascaraNieblaTexel;
            float _HoverCueva;
            float4 vert(appdata_base v, out float altura : TEXCOORD0) : SV_POSITION
            {
                // Separar las traviesas bajas del contorno de la bóveda.
                altura = v.texcoord.z == 3.25 ? -1 : v.vertex.y + .035;
                return UnityObjectToClipPos(v.vertex);
            }
            float4 frag(float4 pos : SV_POSITION, float altura : TEXCOORD0) : SV_Target
            {
                clip(altura);
                float escena = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture,pos.xy*_MascaraNieblaTexel.xy));
                float visible = step(LinearEyeDepth(pos.z)-.25,escena);
                return float4(1,1,_HoverCueva,1)*visible;
            }
            ENDCG
        }

        // Sólo los puntos del atajo señalado atraviesan la niebla, sin despejar la franja.
        Pass
        {
            ColorMask R
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            float4 _MascaraNieblaTexel;
            float4 vert(appdata_base v, out float2 uv : TEXCOORD0) : SV_POSITION
            {
                uv = v.texcoord.xy;
                return UnityObjectToClipPos(v.vertex);
            }
            float4 frag(float4 pos : SV_POSITION, float2 uv : TEXCOORD0) : SV_Target
            {
                float escena = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture,pos.xy*_MascaraNieblaTexel.xy));
                float visible = step(LinearEyeDepth(pos.z)-.04,escena);
                float2 delta = float2((frac(uv.x+.5)-.5)*.305,(uv.y-.5)*.23);
                return visible*(1-smoothstep(.077,.105,length(delta)));
            }
            ENDCG
        }
    }

    Fallback Off
}
