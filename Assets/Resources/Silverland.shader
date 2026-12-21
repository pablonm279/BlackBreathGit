Shader "BlackBreath/Silverland"
{
    Properties
    {
        [PerRendererData] _MainTex ("Marca", 2D) = "black" {}
        _Fase ("Segundos", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _Fase;
            struct Salida { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };

            Salida vert(appdata_full v)
            {
                Salida o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.color = v.color;
                return o;
            }

            half4 frag(Salida i) : SV_Target
            {
                // Coordenadas del dibujo vectorial. Los espacios entre figuras separan las capas.
                float2 p = float2(abs(i.uv.x - .5) * 1024, (1 - i.uv.y) * 768);
                float t = _Fase;
                float d = length(p - float2(0, 62));
                float pulso = exp2(-pow(abs(t - 1.57) * 4.1, 2.0));
                float2 uv = i.uv;
                float luz;
                if (p.y < 119 && p.x < 37)
                {
                    float entrada = smoothstep(1.23, 1.62, t);
                    uv = (uv - float2(.5, 706.0/768)) / (.68 + .32*entrada + .07*pulso)
                       + float2(.5, 706.0/768);
                    luz = entrada * (1 + .65*pulso) * step(abs(uv.x - .5), .036) * step(.85, uv.y);
                }
                else if (p.y < 378 && (p.y < 120 || p.x > .62*p.y))
                {
                    // Las dos mitades del arco se encuentran junto a la estrella.
                    float avance = 1 - atan2(p.x, 319 - p.y) / 1.78;
                    float frente = t - .14 - avance * 1.22;
                    luz = smoothstep(-.15, .3, frente) * (1 + .48*exp2(-55*(frente-.2)*(frente-.2)));
                }
                else if (p.y < 510)
                {
                    float altura = (p.y - 125) / 370;
                    float frente = t - 1.48 - .77*altura - p.x*.0005;
                    luz = (.13 * smoothstep(.36, 1.24, t + .35*altura)
                         + .87 * smoothstep(-.36, .36, frente)
                         + .28 * exp2(-23*(frente-.14)*(frente-.14)));
                }
                else if (p.y < 680)
                    luz = smoothstep(1.42, 2.38, t - .00055*p.x);
                else
                    luz = smoothstep(2, 2.74, t - .0009*max(0, p.x - 140));

                half4 marca = tex2D(_MainTex, uv);
                #ifndef UNITY_COLORSPACE_GAMMA
                    luz *= saturate(luz);
                #endif
                half3 plata = marca.rgb * marca.a * luz;
                plata += half3(.10,.13,.16) * pulso * exp2(-d*d / 850) * smoothstep(0, 27, p.y);
                float salida = 1 - smoothstep(3.89, 4.96, t);
                return half4(plata * salida * salida, i.color.a);
            }
            ENDCG
        }
    }
}
