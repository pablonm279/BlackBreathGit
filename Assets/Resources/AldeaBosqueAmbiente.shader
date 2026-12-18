Shader "GDD/Campania/AldeaBosqueAmbiente"
{
    SubShader
    {
        Tags {"Queue"="Transparent-50" "RenderType"="Transparent"}
        Cull Off ZWrite Off Offset -1,-1
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "PasoCaravana.cginc"
            float _NocheAldeaBosque;
            float _AldeaBoveda;
            struct D {float4 pos:SV_POSITION;float3 mundo:TEXCOORD0;float3 uv:TEXCOORD1;float4 color:COLOR;};
            D vert(appdata_full v)
            {
                D o;
                o.uv=v.texcoord.xyz;o.color=v.color;
                if(o.uv.z==1)
                    v.vertex.xyz+=float3(o.uv.x,o.uv.y*.8,o.uv.y*.6)*_DestinoDirecto*(.051+.045*PulsoDestino(_Time.y));
                if(o.uv.z>=2)
                {
                    float t=_Time.y*.244+o.uv.z+unity_ObjectToWorld._m03*.76;
                    float edad=frac(t);
                    float fase=edad*7+_Time.y*1.21;
                    v.vertex.y+=edad*1.44;
                    v.vertex.x+=edad*(.53+.19*sin(fase))+.09*edad*edad;
                    v.vertex.z+=.135*edad*sin(fase*.69);
                    float tam=.29+.91*edad;
                    v.vertex.xyz+=float3(o.uv.x,o.uv.y*.8,o.uv.y*.6)*.265*(tam-1);
                    o.color.a=(1-smoothstep(.18,1,edad))*.34*smoothstep(0,.1,edad);
                }
                o.pos=UnityObjectToClipPos(v.vertex);
                o.mundo=mul(unity_ObjectToWorld,v.vertex).xyz;
                return o;
            }
            float4 frag(D i):SV_Target
            {
                DespejarPaso(i.mundo,i.pos.xy);
                float noche=max(_AldeaBoveda,smoothstep(.15,.94,lerp(_NocheAldeaBosque,1-_PasoLuzDiurna,_NieveNodo)));
                if(i.uv.z<.5)
                {
                    float f=i.color.g*noche*lerp(1,.66,_AldeaBoveda);
                    return float4(lerp(float3(.017,.01,.006),float3(.96,.384,.059),f),
                        i.color.b*max(f*.39,i.color.r*.72));
                }
                if(i.uv.z<1.5)
                    return float4(1,.48,.105,(.41*noche+BrilloDestino()*(.13+.17*PulsoDestino(_Time.y)))*
                        pow(saturate(1-length(i.uv.xy)),lerp(2.5,2.16,_DestinoDirecto)));
                float2 p=i.uv.xy;
                p.x+=.108*sin(p.y*6+_Time.y*2+i.uv.z*14);
                p.y+=.09*cos(6*p.x+_Time.y*1.24);
                float densidad=pow(saturate(1-dot(p,p)),2);
                return float4(lerp(float3(.42,.403,.367),float3(.18,.18,.194),noche),i.color.a*densidad);
            }
            ENDCG
        }
    }
}
