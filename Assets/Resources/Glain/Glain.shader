Shader "BlackBreath/Glain"
{
    Properties
    {
        _MainTex ("Glain", 2D) = "white" {}
        _Color ("Hora", Color) = (1,1,1,1)
        _Lluvia ("Lluvia", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_ST, _Color;
            float _Lluvia;
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            V vert(appdata_base v)
            {
                V o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.texcoord, _MainTex);
                return o;
            }
            // El suelo conserva sus coordenadas. Arriba del lindero se mueve el bosque.
            float4 _Bosque;
            float2 paisaje(float2 uv)
            {
                float y=uv.y-abs(_Bosque.w);
                float peso=smoothstep(-.023,.062,y);
                float2 delta=(uv-float2(.53,.51))*_Bosque.z-_Bosque.xy;
                delta.y*=smoothstep(.0,.135,y);
                return uv+peso*delta;
            }
            fixed4 frag(V i):SV_Target
            {
                float2 uv = i.uv;
                // Recuperar las copas y el arco sobre el lindero elevado.
                float cielo = clamp(.94-(.60*_MainTex_ST.y+_MainTex_ST.w),0,.084);
                uv.y += cielo*saturate((uv.y-abs(_Bosque.w))/.29);
                float2 fondo = paisaje(uv);
                float3 c = tex2D(_MainTex,fondo).rgb;
                float t = _Time.y;
                float y = uv.y-_Bosque.w;
                if (_Bosque.w>0 && abs(y)<.065)
                {
                    // Superponer tierra y raices con una orilla irregular, sin repetir el corte.
                    float x=uv.x*47;
                    float borde=.007*sin(x)+.004*sin(2.38*x)+.002*sin(7.15*x);
                    float r=sqrt(y*y+.00036);
                    float margen=.007*(1-smoothstep(.012,.061,abs(y)));
                    float2 raiz=float2(fondo.x,_Bosque.w+.5*(y+r)+margen);
                    float2 suelo=float2(uv.x,_Bosque.w+.5*(y-r)-margen);
                    float3 unionClaro=lerp(tex2D(_MainTex,suelo).rgb,tex2D(_MainTex,raiz).rgb,
                        smoothstep(-.009,.014,y-borde));
                    c=lerp(unionClaro,c,smoothstep(.03,.064,abs(y)));
                }
                // Reflejos breves y dispersos sobre la tierra mojada.
                if (_Lluvia > .5 && uv.y < .54)
                {
                    float2 celda = uv*float2(16,9);
                    float ciclo = t*.36;
                    float3 semilla = float3(floor(celda),floor(ciclo));
                    float3 azar = frac(sin(mul(float3x3(71,23,17, 31,53,37, 13,89,47),semilla))*4321.7);
                    float pulso = saturate(1-abs(frac(ciclo)-(.08+.84*azar.z))*17);
                    float2 d = abs(frac(celda)-(.12+.76*azar.xy));
                    float brillo = saturate(1-d.x*20-d.y*88) + saturate(1-d.x*95-d.y*36)*.45;
                    c += float3(.055,.068,.08)*brillo*pulso*pulso*(1-smoothstep(.45,.54,uv.y));
                }
                // Aros dispersos en los charcos laterales.
                if (_Lluvia > .5 && uv.y < .58 && abs(uv.x-.5) > .31)
                {
                    float2 p = uv*float2(18,38);
                    float h = frac(sin(dot(floor(p),float2(71.3,23.7)))*4321.7);
                    float edad = frac(.82*t+h);
                    float d = abs(length(frac(p)-.5)-edad*.42);
                    float aro = (1-smoothstep(.008,.053,d)) * (1-edad) * step(.78,h);
                    c += float3(.075,.086,.1)*aro*smoothstep(.31,.44,abs(uv.x-.5));
                }
                return fixed4(c*_Color.rgb,1);
            }
            ENDCG
        }
    }
}
