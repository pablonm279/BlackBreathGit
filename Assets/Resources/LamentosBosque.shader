Shader "GDD/Campania/LamentosBosque"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "PasoCaravana.cginc"

            float _NocheAldeaBosque;
            struct Datos
            {
                float4 pos : SV_POSITION;
                float3 uv : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float3 mundo : TEXCOORD2;
                float4 color : COLOR;
            };

            Datos vert(appdata_full v)
            {
                Datos o;
                o.uv = v.texcoord.xyz;
                o.color = v.color;
                o.color.a = v.texcoord2.w;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.mundo = mul(unity_ObjectToWorld,v.vertex).xyz;
                o.pos = UnityObjectToClipPos(v.vertex);
                return o;
            }

            float4 frag(Datos i) : SV_Target
            {
                DespejarPaso(i.mundo,i.pos.xy);
                float3 n=normalize(i.normal+.00001);
                float3 vista=normalize(_WorldSpaceCameraPos-i.mundo);
                if (dot(vista,n)<0) n=-n;
                float dia=1-saturate(_NocheAldeaBosque);
                float sol=saturate(dot(n,normalize(float3(-.61,.77,-.34))));
                float filo=pow(1-saturate(dot(n,vista)),3);
                float luz=.18+.36*smoothstep(.2,.31,sol)+.62*sol;
                float3 c=i.color.rgb*luz*lerp(float3(.43,.60,.82),1,dia);
                // La cara queda iluminada desde las hendiduras, sin encender el suelo ni la niebla.
                float pulso=BrilloDestino()*(.58+.42*PulsoDestino(_Time.y));
                if (i.uv.z>3.5)
                {
                    float ang=i.uv.x*50.265+sin(i.uv.y*13+i.uv.x*7)*1.27;
                    float veta=cos(ang)+.36*cos(ang*2.5+i.uv.y*14);
                    float detalle=1-smoothstep(1.1,5.4,fwidth(ang));
                    c*=lerp(.87,.42+.76*smoothstep(-.65,.11,veta),detalle);
                    c+=float3(.22,.125,.054)*filo*(.42+.58*sol);
                    // Mantener las cejas y las astillas del mascarón legibles en la penumbra.
                    c+=i.color.a*(1-dia)*i.color.rgb*float3(.58,.71,.68)*(.28+sol+filo);
                }
                else if(i.uv.z>2.5)
                {
                    c*=.76+.38*i.uv.y;
                    c+=float3(.18,.077,.013)*filo;
                }
                else if(i.uv.z>1.5)
                {
                    c=float3(.042,1.29,.87)*(1.12+pulso+.48*(1-dia));
                }
                c+=i.color.a*pulso*(.28*c+float3(.059,.032,.012)*filo);
                #ifdef UNITY_COLORSPACE_GAMMA
                    c=LinearToGammaSpace(c);
                #endif
                return float4(c,1);
            }
            ENDCG
        }
    }
}
