Shader "BlackBreath/Paso/Hogueras"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float _PasoFuerzaAldea, _PasoLuzDiurna;
            float4 _PasoVientoGlobal;
            struct Entrada { float4 centro:POSITION; float2 uv:TEXCOORD0; float2 ciclo:TEXCOORD1; };
            struct Salida { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float4 color:TEXCOORD1; };

            Salida vert(Entrada v)
            {
                Salida o;
                float3 p=mul(unity_ObjectToWorld,v.centro).xyz;
                float semilla=v.ciclo.x;
                float t=_Time.y;
                float r=v.ciclo.y*length(unity_ObjectToWorld._m01_m11_m21);
                float latido=sin(t*7+p.z)+.43*cos(t*13+p.x);
                float3 naranja=lerp(float3(1,.193,.015),float3(1,.018,.003),_PasoFuerzaAldea);
                if(semilla<0)
                {
                    r*=1.22+.093*latido+_PasoFuerzaAldea*.46;
                    p.z-=.46;
                    o.color=float4(naranja,.45+.04*latido);
                }
                else
                {
                    bool chispa=semilla>1;
                    float edad=frac(t*(chispa ? .7 : .29)+semilla+p.z*.079);
                    p.y+=edad*r*(chispa ? 1.74 : 3.44);
                    p.xz+=_PasoVientoGlobal.xy*edad*edad*r*(chispa ? .81 : 2.84);
                    p.x+=sin(semilla*53+edad*5)*edad*r*.37;
                    float opacidad=sin(edad*3.14159);
                    r*=chispa ? .029 : .32+edad*.86;
                    o.color=chispa ? float4(naranja*2,opacidad) :
                        float4(lerp(.014,.038,_PasoLuzDiurna).xxx,opacidad*.29);
                }
                float3 vista=UnityWorldToViewPos(p);
                vista.xy+=v.uv*r;
                o.pos=mul(UNITY_MATRIX_P,float4(vista,1));
                o.uv=v.uv;
                return o;
            }

            half4 frag(Salida i):SV_Target
            {
                float mascara=saturate(1-dot(i.uv,i.uv));
                return half4(i.color.rgb,i.color.a*mascara*mascara*mascara);
            }
            ENDCG
        }
    }
}
