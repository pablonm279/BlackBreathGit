Shader "UI/RetratoCampania"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Brillo ("Brillo", Range(0, 1)) = 0.85
        _Saturacion ("Saturación", Range(0, 1)) = 0.4
        _Contraste ("Contraste", Range(0, 1)) = 1
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Alpha Clip", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            sampler2D _MainTex;
            float4 _ClipRect;
            half _Brillo, _Saturacion, _Contraste;

            struct Datos
            {
                float4 posicion : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 posicionUI : TEXCOORD1;
                half4 color : COLOR;
            };

            Datos vert(appdata_full v)
            {
                Datos o;
                o.posicion = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.posicionUI = v.vertex.xy;
                o.color = v.color;
                return o;
            }

            half4 frag(Datos i) : SV_Target
            {
                half4 c = tex2D(_MainTex, i.uv);
                // Ajustar el brillo en el espacio visible antes del tinte de la interfaz.
                #ifndef UNITY_COLORSPACE_GAMMA
                c.rgb = LinearToGammaSpace(c.rgb);
                #endif
                half gris = dot(c.rgb, half3(0.299, 0.587, 0.114));
                c.rgb = lerp(gris.xxx, c.rgb, _Saturacion);
                c.rgb = ((c.rgb - 0.5h) * _Contraste + 0.5h) * _Brillo;
                #ifndef UNITY_COLORSPACE_GAMMA
                c.rgb = UIGammaToLinear(c.rgb);
                #endif
                c *= i.color;
                #ifdef UNITY_UI_CLIP_RECT
                c.a *= UnityGet2DClipping(i.posicionUI, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(c.a - 0.001);
                #endif
                c.rgb *= c.a;
                return c;
            }
            ENDCG
        }
    }
}
