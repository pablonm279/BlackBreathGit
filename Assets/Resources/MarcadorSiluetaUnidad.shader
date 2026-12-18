Shader "BlackBreath/UI/MarcadorSiluetaUnidad"
{
    Properties
    {
        [PerRendererData] _MainTex ("Ilustración", 2D) = "white" {}
        _Marca ("Señalador", Color) = (1, 0.045, 0.025, 1)
        _Escondida ("Escondida", Float) = 0
        _Sombreada ("Fuera de la acción", Float) = 0
        _ProvocacionSombra ("Sombra en turno provocado", Float) = 0
        _ProvocadorLuz ("Contorno del provocador", Float) = 0
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="True" }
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
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            sampler2D _MainTex;
            half4 _Marca;
            half _Escondida;
            half _Sombreada;
            half _ProvocacionSombra;
            half _ProvocadorLuz;
            float4 _ClipRect;
            half4 _TextureSampleAdd;
            int _UIVertexColorAlwaysGammaSpace;

            struct Interpolado
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 local : TEXCOORD1;
                half4 color : COLOR;
            };

            Interpolado vert(appdata_full v)
            {
                Interpolado o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.local = v.vertex.xy;
                o.color = v.color;
                #ifndef UNITY_COLORSPACE_GAMMA
                if (_UIVertexColorAlwaysGammaSpace != 0)
                    o.color.rgb = UIGammaToLinear(o.color.rgb);
                #endif
                return o;
            }

            half4 frag(Interpolado i) : SV_Target
            {
                half4 texel = tex2D(_MainTex, i.uv) + _TextureSampleAdd;
                half4 color = texel * i.color;
                // Borde interior en píxeles de pantalla. Nunca extender el alfa de la pose.
                float2 dx = ddx(i.uv) * 1.35;
                float2 dy = ddy(i.uv) * 1.35;
                half minimoX = min(tex2D(_MainTex, i.uv + dx).a, tex2D(_MainTex, i.uv - dx).a);
                half minimoY = min(tex2D(_MainTex, i.uv + dy).a, tex2D(_MainTex, i.uv - dy).a);
                half borde = saturate(texel.a - min(minimoX, minimoY));

                // Shadow usa vértices negros. Las motas casi transparentes conservan su color original.
                half figura = smoothstep(0.06, 0.45, texel.a) * saturate(dot(i.color.rgb, half3(1,1,1)));
                half pulso = 0.5 + 0.5 * sin(_Time.y * 4.712389);
                half luz = dot(color.rgb, half3(0.2126, 0.7152, 0.0722));
                // El sigilo conserva la tinta y enfría las luces dentro de la silueta.
                half respiracion = 0.5 + 0.5 * sin(_Time.y * 2.45);
                half3 sigilo = color.rgb * 0.09 + luz * half3(0.10, 0.18, 0.26);
                sigilo += borde * half3(0.07, 0.14, 0.19) * (0.62 + 0.28 * respiracion);
                half3 baseFigura = lerp(color.rgb, sigilo, _Escondida);
                baseFigura *= 1.0 - _ProvocacionSombra * (1.0 - .66 * _Escondida);

                // Durante la selección sobre sigilo, el borde lleva la mayor parte del color.
                half3 tinta = baseFigura * 0.50 + _Marca.rgb * (0.23 + luz * 0.55);
                half intensidad = (0.54 + pulso * 0.26) * (1.0 - 0.78 * _Escondida);
                half3 marcado = lerp(baseFigura, tinta, intensidad);
                marcado = lerp(marcado, _Marca.rgb, borde * (0.68 + pulso * 0.20));
                half3 resultado = lerp(baseFigura, marcado, _Marca.a);
                resultado = lerp(resultado, color.rgb * 0.115, _Sombreada);
                // Luz interior quieta. El indicador de selección conserva prioridad.
                half filoProvocador = borde * _ProvocadorLuz * (1.0 - .78 * _Marca.a);
                resultado = lerp(resultado, half3(.89,.17,.115), filoProvocador);
                color.rgb = lerp(color.rgb, resultado, figura);

                #ifdef UNITY_UI_CLIP_RECT
                color.a *= UnityGet2DClipping(i.local, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(color.a - 0.001);
                #endif
                color.rgb *= color.a;
                return color;
            }
            ENDCG
        }
    }
}
