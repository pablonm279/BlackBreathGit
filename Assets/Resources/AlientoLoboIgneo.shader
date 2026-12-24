Shader "BlackBreath/AlientoIgneo"
{
    Properties
    {
        _Llama ("Fuego del bosque", 2D) = "black" {}
        _Edad ("Tiempo de exhalación", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _Llama;
            float _Edad;
            struct Entrada { float4 p:POSITION; float2 uv:TEXCOORD0; float2 capa:TEXCOORD1; fixed4 color:COLOR; };
            struct Interp { float4 p:SV_POSITION; float3 uv:TEXCOORD0; half opacidad:TEXCOORD1; };
            Interp vert(Entrada v)
            {
                Interp o;
                o.p=UnityObjectToClipPos(v.p);
                o.uv=float3(v.uv,v.capa.x);
                o.opacidad=v.color.a;
                return o;
            }

            // Mismo atlas 16x4 del bosque, orientado a lo largo del soplo.
            half4 fotograma(float n, float2 uv)
            {
                float2 celda=float2(fmod(n,16),3-floor(fmod(n,64)/16));
                return tex2Dlod(_Llama,float4((celda+clamp(uv,.014,.986))/float2(16,4),0,0));
            }
            half4 llama(float n,float2 uv)
            {
                return lerp(fotograma(floor(n),uv),fotograma(floor(n)+1,uv),frac(n));
            }
            half4 frag(Interp i):SV_Target
            {
                float t=i.uv.x, y=i.uv.y, j=i.uv.z;
                float tiempo=_Edad*29;
                // Rescoldo sobre el blanco. Tres capas por lengua, de fuera hacia dentro.
                if(j>=32)
                {
                    float banda=j-32;
                    float nivel=fmod(banda,3);
                    half4 fuego=llama(tiempo+floor(banda/3)*11.7,float2(.5+y*.42,.10+t*.85));
                    half brillo=saturate(fuego.g+fuego.r*.36);
                    half centro=saturate(1-abs(y));
                    half densidad=nivel<.5 ? centro*centro*.43 : fuego.a*.77*sqrt(centro);
                    half3 color=lerp(half3(1.46,.068,.003),half3(2.15,.72,.064),brillo);
                    if(nivel>1.5) color+=half3(.28,.42,.19)*brillo;
                    half peso=densidad*i.opacidad;
                    return half4(color*peso,peso*(nivel<.5 ? .28 : .84));
                }
                float fase=floor(j*.5)*11.13;
                float correr=t*3.75-_Edad*4.45;
                float deriva=sin(18*t-26*_Edad+.32*j)*.067;
                half4 fin=llama(tiempo+fase,float2(.5+y*.43+deriva,.12+t*.82));
                // Superponer remolinos con fases distintas y fundir las juntas.
                float z=frac(correr);
                half4 a=llama(tiempo+13+fase,float2(.48+y*.42,.12+.79*z));
                half4 b=llama(tiempo+39+fase,float2(.49-y*.4+deriva,.10+.80*frac(correr+.5)));
                half4 gas=lerp(b,a,smoothstep(0,.29,min(z,1-z)));
                half calor=saturate(dot(gas.rgb,half3(.46,.44,.10))*.85+gas.a*.45);
                half centro=saturate(1-abs(y));
                half peso=i.opacidad;
                if(j<.5)
                {
                    half luz=centro*centro*peso*(.75+.5*calor);
                    return half4(half3(1.35,.18,.012)*luz,luz*.14);
                }
                if(j<3.5)
                {
                    half base=smoothstep(.0,.68,centro)*(.41+.59*calor);
                    half fuerza=saturate(.10*j+calor*.58+fin.r*.17);
                    half3 tono=lerp(half3(1.35,.055,.002),half3(2.18,.62,.028),fuerza*fuerza);
                    tono=lerp(tono,half3(2.28,1.43,.41),saturate((j-2)*.7+calor*.55-.28));
                    half op=base*peso;
                    return half4(tono*op,op*.78);
                }
                half detalle=saturate(fin.a*.77+gas.a*.36+calor*.27);
                half alpha=peso*detalle*smoothstep(.0,.59,centro)*.87;
                half3 brasa=lerp(half3(1.12,.024,.001),half3(1.98,.56,.031),saturate(fin.g*.82+calor*.43));
                return half4(brasa*alpha,alpha*.83);
            }
            ENDCG
        }
    }
}
