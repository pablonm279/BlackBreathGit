Shader "BlackBreath/PaisajePrepartida"
{
    Properties
    {
        [PerRendererData] _MainTex ("Paisaje", 2D) = "white" {}
        _Ruido ("Ruido", 2D) = "gray" {}
        _Zona ("Zona", Float) = 0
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
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex, _Ruido;
            float _Reloj, _Zona;
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            v2f vert(float4 p:POSITION, float2 uv:TEXCOORD0, half4 c:COLOR)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(p);
                o.uv = uv;
                o.color = c;
                return o;
            }

            float ruido(float2 p)
            {
                float2 f = frac(p);
                return tex2D(_Ruido,(floor(p)+f*f*(3-2*f)+.5)/128).r;
            }
            float bruma(float2 p)
            {
                return .56*ruido(p)+.29*ruido(p*2.13+17)+.15*ruido(p*4.6);
            }
            float halo(float2 p) { return exp2(-dot(p,p)); }

            // Una mota por celda, con brillo y posición independientes.
            float motas(float2 p, float2 radio, float t)
            {
                float2 id = floor(p);
                float3 azar = frac(float3(id.xyx)*float3(.1031,.1030,.0973));
                azar += dot(azar,azar.yzx+33.33);
                azar = frac((azar.xxy+azar.yzz)*azar.zyx);
                float2 d = frac(p)-.15-.7*azar.xy;
                d.x += .045*sin(t+azar.y*19);
                return halo(d/radio)*azar.z*(.6+.4*sin(t*1.7+azar.x*25));
            }

            half4 frag(v2f i):SV_Target
            {
                float t = _Reloj;
                float2 uv = i.uv;
                // El grabado de Nedukazal tiene márgenes transparentes a izquierda y abajo.
                if (_Zona > 2.5) uv = uv*.854+float2(.089,.14);
                float2 p = uv + float2(.0035*sin(t*.30),.0021*sin(t*.22));
                float2 cielo = p*float2(6,9)-float2(t*.094,0);
                float nube = bruma(cielo)-.5;
                float altura = smoothstep(.54,.91,p.y);
                float2 muestra = p;
                if (_Zona < 2.5)
                    muestra.x += altura*(.004*sin(.31*t)+.006*nube);
                half4 fondo = tex2D(_MainTex,saturate(muestra));
                float3 c = fondo.rgb;
                float2 plano = uv*float2(1.78,1);
                if (_Zona < 1.5)
                {
                    float2 h = p-float2(.674,.653);
                    // El resplandor sigue al horizonte, sin pulsos ni puntos de luz.
                    c *= 1 + .20*nube*altura;
                    c += float3(.024,.006,.001)*halo(h*float2(4,27));
                    float humo = bruma(p*float2(28,9)-float2(.30,.48)*t);
                    c = lerp(c,float3(.108,.087,.074),.30*humo*humo*halo((h-float2(0,.056))*float2(3,11)));
                }
                else if (_Zona < 2.5)
                {
                    float viento = .72+.34*sin(t*.81);
                    float avance = t*.69-.34*cos(t*.81);
                    float velo = bruma(p*float2(5,36)+float2(avance,t*.055));
                    c *= 1+.21*nube*altura;
                    c = lerp(c,float3(.51,.62,.68),.14*viento*velo*velo*halo(float2(0,(p.y-.56)*6)));
                    float2 ruta = float2(avance,t*.29);
                    float nieve = motas(plano*11+ruta,float2(.016,.014),t);
                    nieve += motas(plano*6.5+ruta*1.35,float2(.024,.012),t*.83);
                    c += float3(.37,.43,.49)*nieve*viento;
                }
                else
                {
                    float2 puerta = p-float2(.618,.703);
                    float pulso = .57+.35*sin(t*.96)+.14*sin(t*2.3);
                    c += float3(.077,.019,.005)*pulso*(halo(puerta*float2(96,37))+.30*halo(puerta*float2(21,18)));
                    float polvo = bruma(p*float2(7,31)-float2(t*.245,0));
                    float valle = halo(float2(0,(p.y-.54+.08*sin(5*p.x))*8));
                    c *= 1+.25*nube*altura;
                    c += float3(.036,.032,.028)*valle*polvo*polvo;
                    c += float3(.24,.20,.15)*motas(plano*5.6+float2(.056,.127)*t,float2(.013,.017),t*.54)*valle;
                }
                return half4(lerp(fondo.rgb,c,smoothstep(.38,.56,i.uv.y)),fondo.a)*i.color;
            }
            ENDCG
        }
    }
}
