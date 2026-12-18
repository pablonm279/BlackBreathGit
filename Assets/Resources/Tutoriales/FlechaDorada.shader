Shader "UI/Tutorial/FlechaDorada"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Dorado", Color) = (0.98, 0.81, 0.38, 1)
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "CanUseSpriteAtlas" = "True" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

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
                float2 posicionUI : TEXCOORD1;
                fixed4 color : COLOR;
            };

            sampler2D _MainTex;
            fixed4 _Color;
            float4 _ClipRect;

            Varying vert(Entrada v)
            {
                Varying o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.posicionUI = v.vertex.xy;
                o.color = v.color;
                return o;
            }

            fixed4 frag(Varying i) : SV_Target
            {
                fixed4 sprite = tex2D(_MainTex, i.uv);
                // El botón y su animación pueden variar el brillo sin cambiar el tono dorado.
                fixed brillo = max(i.color.r, max(i.color.g, i.color.b));
                fixed4 tono = fixed4(_Color.rgb * lerp(0.7, 1.0, brillo) * lerp(0.86, 1.0, sprite.b),
                    sprite.a * i.color.a * _Color.a);
                #ifdef UNITY_UI_CLIP_RECT
                tono.a *= UnityGet2DClipping(i.posicionUI, _ClipRect);
                #endif
                return tono;
            }
            ENDCG
        }
    }
}
