Shader "UI/Bitacora/RetratoHomenaje"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _LimitesSprite ("Límites UV", Vector) = (0, 0, 1, 1)
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "CanUseSpriteAtlas" = "True" }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha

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

            struct Varying
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float4 _LimitesSprite;

            Varying vert(Entrada v)
            {
                Varying o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            fixed4 Muestra(float2 uv)
            {
                float2 margen = _MainTex_TexelSize.xy * 0.5;
                fixed4 muestra = tex2D(_MainTex, clamp(uv, _LimitesSprite.xy + margen, _LimitesSprite.zw - margen));
                muestra.rgb *= muestra.a;
                return muestra;
            }

            fixed4 frag(Varying i) : SV_Target
            {
                float2 paso = max(_MainTex_TexelSize.xy, fwidth(i.uv) * 1.35);
                fixed4 pixel = Muestra(i.uv) * 0.48;
                pixel += Muestra(i.uv + float2(paso.x, 0)) * 0.13;
                pixel += Muestra(i.uv - float2(paso.x, 0)) * 0.13;
                pixel += Muestra(i.uv + float2(0, paso.y)) * 0.13;
                pixel += Muestra(i.uv - float2(0, paso.y)) * 0.13;
                float luz = dot(pixel.rgb, float3(0.299, 0.587, 0.114));
                pixel.rgb = (lerp(pixel.rgb, luz.xxx, 0.78) * 0.96 + 0.04 * pixel.a) * i.color.rgb;
                return pixel * i.color.a;
            }
            ENDCG
        }
    }
}
