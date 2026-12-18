Shader "UI/Tutorial/HaloObjetivo"
{
    Properties
    {
        [PerRendererData] _MainTex ("Textura de UI", 2D) = "white" {}
        _Silueta ("Silueta", 2D) = "white" {}
        _UvsSilueta ("UV de la silueta", Vector) = (0, 0, 1, 1)
        _Zona ("Tamaño y difusión", Vector) = (100, 100, 14, 0)
        _UsarSilueta ("Usar silueta", Float) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            struct Varying
            {
                float4 posicion : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            sampler2D _Silueta;
            float4 _Silueta_TexelSize;
            float4 _UvsSilueta;
            float4 _Zona;
            float _UsarSilueta;

            Varying vert(appdata_full v)
            {
                Varying o;
                o.posicion = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.color = v.color;
                return o;
            }

            float OpacidadEn(float2 uv)
            {
                float dentro = step(0, uv.x) * step(0, uv.y) * step(uv.x, 1) * step(uv.y, 1);
                float2 medioTexel = _Silueta_TexelSize.xy * .5;
                float2 tex = lerp(_UvsSilueta.xy + medioTexel, _UvsSilueta.zw - medioTexel, saturate(uv));
                return tex2D(_Silueta, tex).a * dentro;
            }

            float MediaCircular(float2 uv, float2 radio, float rotacion)
            {
                float2 eje = float2(cos(rotacion), sin(rotacion));
                float2 normal = float2(-eje.y, eje.x);
                float2 a = eje * radio;
                float2 b = normal * radio;
                float2 c = (eje + normal) * (.707107 * radio);
                float2 d = (eje - normal) * (.707107 * radio);
                return (OpacidadEn(uv + a) + OpacidadEn(uv - a)
                    + OpacidadEn(uv + b) + OpacidadEn(uv - b)
                    + OpacidadEn(uv + c) + OpacidadEn(uv - c)
                    + OpacidadEn(uv + d) + OpacidadEn(uv - d)) * .125;
            }

            fixed4 frag(Varying i) : SV_Target
            {
                float opacidad;
                if (_UsarSilueta > .5)
                {
                    float2 radio = _Zona.z / _Zona.xy;
                    float2 uv = (i.uv - .5) * (1 + 2 * radio) + .5;
                    float centro = OpacidadEn(uv);
                    if (_UsarSilueta > 1.5)
                    {
                        float2 x = float2(radio.x, 0);
                        float2 y = float2(0, radio.y);
                        float horizontal = max(OpacidadEn(uv + x), OpacidadEn(uv - x));
                        float vertical = max(OpacidadEn(uv + y), OpacidadEn(uv - y));
                        opacidad = saturate(max(horizontal, vertical) - centro);
                    }
                    else
                    {
                        float bruma = .67 * MediaCircular(uv, radio * .22, 0)
                            + .58 * MediaCircular(uv, radio * .48, .19635)
                            + .24 * MediaCircular(uv, radio * .80, .39270);
                        opacidad = bruma * (1 - smoothstep(.06, .85, centro));
                    }
                }
                else
                {
                    float2 p = (i.uv - .5) * 2;
                    float caida = saturate(1 - dot(p, p));
                    opacidad = .30 * caida * caida;
                }

                return fixed4(i.color.rgb, i.color.a * opacidad);
            }
            ENDCG
        }
    }
}

