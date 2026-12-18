Shader "BlackBreath/Caravana/Estampado"
{
    Properties
    {
        _MainTex ("Pigmento sRGB", 2D) = "white" {}
        _Visibilidad ("Visibilidad", Range(0, 1)) = 1
        _Relieve ("Relieve de la tela", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Cull Off
        ZWrite On

        CGINCLUDE
        #include "UnityCG.cginc"
        sampler2D _MainTex;
        half _Visibilidad, _Relieve;

        void Cobertura(float2 posicion)
        {
            if (_Visibilidad < 1)
            {
                float2 px = floor(posicion);
                clip(_Visibilidad - .0001 - frac(52.982 * frac(dot(px, float2(.06711, .00584)))));
            }
        }
        ENDCG

        // La tinta no responde al RGB de la luz, al brillo especular ni a la niebla
        // del material. El relieve solo atenúa el pigmento; jamás agrega blanco.
        Pass
        {
            Tags { "LightMode"="Always" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag

            struct Malla
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
            };
            struct Fragmento
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                half3 normalLocal : TEXCOORD1;
            };
            Fragmento Vert(Malla v)
            {
                Fragmento o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.normalLocal = v.normal;
                return o;
            }
            half4 Frag(Fragmento i) : SV_Target
            {
                Cobertura(i.pos.xy);
                // En un proyecto lineal la GPU convierte desde sRGB al muestrear.
                // No aplicar gamma manual ni saturación/contraste por canal.
                half3 pigmento = tex2D(_MainTex, i.uv).rgb;
                half3 n = normalize(i.normalLocal);
                n *= n.x < 0 ? -1 : 1; // el pliegue coincide en ambas caras
                half pliegue = 1 - smoothstep(.22h,.88h,dot(n,half3(.900h,.303h,.313h)));
                half2 f = i.uv * half2(116,62);
                half filtro = 1 - smoothstep(.19h,.58h,max(fwidth(f.x),fwidth(f.y)));
                half trama = .5h + .5h * cos(f.x * 6.28318h) * cos(f.y * 6.28318h);
                half tono = 1 - _Relieve * (.095h * pliegue + .023h * trama * filtro);
                return half4(pigmento * tono,1);
            }
            ENDCG
        }

        // No recibe tintes de luces, pero sigue ocluyendo y proyectando sombra.
        Pass
        {
            Name "SHADOWCASTER"
            Tags { "LightMode"="ShadowCaster" }
            ZTest LEqual
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex SombraVert
            #pragma fragment SombraFrag
            #pragma multi_compile_shadowcaster

            struct Sombra { V2F_SHADOW_CASTER; };
            Sombra SombraVert(appdata_base v)
            {
                Sombra o;
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }
            float4 SombraFrag(Sombra i) : SV_Target
            {
                Cobertura(i.pos.xy);
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }
    Fallback Off
}
