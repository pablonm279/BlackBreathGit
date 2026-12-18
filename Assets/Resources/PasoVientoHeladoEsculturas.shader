Shader "BlackBreath/Paso/Esculturas"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _PasoPizarra, _PasoNieve, _PasoTundra;
            float4 _PasoVientoGlobal;
            float _PasoLuzDiurna, _PasoBrumaInicio, _PasoFuerzaAldea;

            struct Entrada { float4 p:POSITION; float4 color:COLOR; float4 datos:TEXCOORD0; };
            struct Salida { float4 pos:SV_POSITION; float4 color:TEXCOORD2; float3 mundo:TEXCOORD0; float4 datos:TEXCOORD1; };

            Salida vert(Entrada i)
            {
                Salida o;
                float3 p = mul(unity_ObjectToWorld,i.p).xyz;
                float t = _Time.y;
                if(i.datos.x==1)
                {
                    float fase = p.x*16+t*5.3;
                    p.yz += float2(sin(fase)*.08,cos(fase)*.14)*i.datos.y*(.52+_PasoVientoGlobal.z);
                }
                o.pos = UnityWorldToClipPos(p);
                o.mundo = p;
                // La pendiente de nieve almacena su normal en el color con alfa cero.
                o.color = float4(i.color.a<.5 ? i.color.rgb*2-1 : GammaToLinearSpace(i.color.rgb),i.color.a);
                o.datos = i.datos;
                return o;
            }

            // El dibujo sigue el despiece de la tienda. Las marcas se desgastan
            // con el grano y las puntadas desaparecen al alejar la cámara.
            float3 Piel(float3 base, float2 st, float estilo, float3 n, float grano, float veta)
            {
                float u=st.x, t=st.y;
                float2 pelo=float2(u*1.34+t*.12,t*.28);
                float fibra=tex2D(_PasoPizarra,pelo).r;
                float curtido=tex2D(_PasoNieve,st*float2(.3,.68)).r;
                half arruga=abs(frac(u+.5)-.5);
                half borde=1-smoothstep(.02,.24,arruga);
                half luzPiel=lerp(.77,1.13,smoothstep(.05,.49,t))*(1-.18*borde);
                float3 color=base*(.62+.62*curtido+.73*fibra+.31*veta)*luzPiel;
                // Dos signos en ocre claro a los lados del acceso, sin anillo de color.
                float lateral=abs(min(u,8-u)-1.5)+.064*(fibra-.2);
                float altura=t+.043*(grano-.43);
                float rombo=lateral*.55+abs(altura-.415);
                float linea=min(abs(rombo-.16),abs(rombo-.24));
                if(estilo<.5) linea=abs(rombo-.17);
                else if(estilo>1.5 && estilo<2.5) linea=max(abs(frac(lateral*3.7+.5)-.5)*.31,abs(altura-.39)+lateral*.52-.2);
                float pix=max(.002,fwidth(t)+.5*fwidth(u));
                float trazo=(1-smoothstep(.009,.024+.42*pix,linea))*(1-smoothstep(.19,.38,pix));
                color=lerp(color,float3(.42,.34,.21),trazo*saturate(.09+grano-.58*veta)*.69);
                float hilo=(1-smoothstep(.024,.054,arruga))*(1-smoothstep(.03,.14,pix));
                color=lerp(color,float3(.30,.22,.135),hilo*smoothstep(.29,.64,frac(15*t+u*.47)));
                // Escarcha discontinua sobre los pliegues expuestos al viento.
                float escarcha=smoothstep(.74,.97,.32*t+.31*n.y+.65*curtido+.32*grano-.19*n.x);
                return lerp(color,float3(.34,.42,.51),escarcha*.24);
            }

            half4 frag(Salida i):SV_Target
            {
                float3 p = i.mundo;
                float tipo = i.datos.x;
                float3 n = normalize(cross(ddy(p),ddx(p)));
                if(dot(n,_WorldSpaceCameraPos-p)<0) n=-n;
                if(i.color.a<.5)
                    n=normalize(lerp(n,i.color.rgb,.82));
                float2 uv = p.xy + p.z*float2(.37,.64);
                // La veta de la pizarra se proyecta casi paralela a la cámara.
                // Usar coordenadas de suelo y grano de nieve en las explanadas.
                if(tipo>6.5) uv=p.xz*float2(.71,.63)+p.y*float2(.31,-.14);
                float roca = tex2D(_PasoPizarra,uv*.28).r;
                float grano = tex2D(_PasoNieve,uv*1.47).r;
                float3 color = i.color.rgb;
                float luz = .41+.61*saturate(dot(n,float3(.54,.79,-.27)))+.11*n.y;
                if(abs(tipo-4)<.3)
                {
                    float fractura = tex2D(_PasoPizarra,float2(uv.x*.54,uv.y*1.73+uv.x*.34)).r;
                    float capa = smoothstep(.29,.82,n.y+1.25*(roca-.24)+1.12*(grano-.54)+.44*(fractura-.25));
                    color = lerp(float3(.083,.094,.116)*(.32+roca*2+fractura*1.27),float3(.33,.4,.53)*(.36+grano*.99),capa);
                }
                else if(abs(tipo-7)<.3)
                {
                    // Mismo manto de nieve y tundra del mapa, con piedra en las caras expuestas.
                    float3 manto=tex2D(_PasoNieve,p.xz*.065).rgb;
                    float3 tundra=tex2D(_PasoTundra,p.xz*.056+p.y*.017).rgb;
                    float capa=smoothstep(.48,.94,n.y+.35*(grano-.48)+.31*(tundra.g-.34));
                    float3 helada=lerp(manto,tundra,.45)*float3(.77,.89,1.06);
                    color=lerp(float3(.10,.12,.155)*(.4+roca*2),helada,capa);
                    color*=lerp(float3(.76,.66,.56),float3(1,1,1),smoothstep(.29,.91,i.datos.z));
                }
                else if(abs(tipo-3)<.3)
                {
                    float veta = tex2D(_PasoNieve,p.xy*float2(2.5,.075)).r;
                    color *= .38+.84*veta;
                }
                float vetaFina=tex2D(_PasoPizarra,uv*float2(3.9,1.63)).r;
                if(abs(tipo-6)<.3)
                    color=Piel(color,i.datos.yw,i.datos.z,n,grano,vetaFina)*luz;
                else if(tipo>6.5) color*=luz*(.82+.35*grano)*i.datos.z;
                else color *= luz*(.46+.74*grano+.89*vetaFina)*i.datos.z;
                if(tipo>6.5) color += float3(.21,.072,.022)*i.datos.w*lerp(float3(1,1,1),float3(1.25,.29,.47),_PasoFuerzaAldea)*(.87+.19*sin(_Time.y*5+p.x));
                if(tipo<1.3) color*=float3(.79,.76,.79);
                float bruma=smoothstep(_PasoBrumaInicio-4,_PasoBrumaInicio+22,p.z);
                float valle=(abs(tipo-4)<.3 || tipo>6.5) ? i.datos.y : 0;
                color=lerp(color,float3(.205,.264,.348),bruma*(.057+.58*valle));
                color*=lerp(float3(.155,.22,.36),float3(.97,.98,1),_PasoLuzDiurna);
                // Una rendija de luz interior, independiente de la intensidad de los rituales.
                if(abs(tipo-5)<.3) color=lerp(color,i.color.rgb,.5);
                return half4(color,1);
            }
            ENDCG
        }
    }
}
