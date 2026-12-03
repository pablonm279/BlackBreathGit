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
                return fixed4(cobertura, cobertura, cobertura, cobertura);
            }
            ENDCG
        }
    }

    Fallback Off
}
