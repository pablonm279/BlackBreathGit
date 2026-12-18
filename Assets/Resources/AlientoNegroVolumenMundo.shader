Shader "GDD/Aliento Negro Volumen Mundo"
{
    Properties
    {
        _Campo ("Densidad precalculada", 3D) = "" {}
        _Tinte ("Paleta de la región", Color) = (.065,.48,.40,1)
        _Aparicion ("Rostro original", 2D) = "black" {}
        _AparicionFrontal ("Rostro frontal", 2D) = "black" {}
        _AparicionPerfil ("Rostro de perfil", 2D) = "black" {}
        _Pasos ("Muestras", Int) = 26
        _Reloj ("Tiempo de simulación", Float) = 0
        _LuzDia ("Luz del mapa", Float) = .6
        _UsarCaras ("Rostros", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }
        Cull Front
        ZTest Always
        ZWrite Off
        Blend One OneMinusSrcAlpha
        CGINCLUDE
        #include "UnityCG.cginc"
        UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
        sampler3D _Campo;
        sampler2D _Aparicion,_AparicionFrontal,_AparicionPerfil;
        float4x4 _MundoAAncla;
        float4 _CajaMin,_CajaMax,_AnclaLocal,_DireccionFlujo,_Tinte,_NieblaAtmosfera,_CentroRostro,_PerfilVertical;
        float _LuzDia,_UsarCaras,_Reloj;
        int _Pasos;
        struct appdata { float4 pos : POSITION; };
        struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float4 screen : TEXCOORD1; };
        v2f vert(appdata v)
        {
            v2f o;
            o.world=mul(unity_ObjectToWorld,v.pos).xyz;
            o.pos=UnityObjectToClipPos(v.pos);
            o.screen=ComputeScreenPos(o.pos);
            return o;
        }

        float EyeDepth(float raw)
        {
            if (unity_OrthoParams.w > .5)
            {
                #if defined(UNITY_REVERSED_Z)
                raw=1.0-raw;
                #endif
                return lerp(_ProjectionParams.y,_ProjectionParams.z,raw);
            }
            return LinearEyeDepth(raw);
        }

        float Atmosfera(float distancia)
        {
            float modo=_NieblaAtmosfera.z;
            if (modo<.5) return saturate(distancia*_NieblaAtmosfera.x+_NieblaAtmosfera.y);
            float f=distancia*_NieblaAtmosfera.x;
            return exp2(-(modo<1.5?f:f*f));
        }

        struct Rostro { float t; float mascara; };
        Rostro PrepararRostro(float3 ro,float3 rd,float3 oL,float3 dL,float t0,float t1,float3 camUp,float3 camRight,float3 camForward)
        {
            Rostro r;
            r.t=-1;
            r.mascara=0;
            if (_UsarCaras<.5) return r;
            float ciclo=floor(_Reloj/20.0);
            float azar=frac((ciclo+1.0)*.618034);
            float fase=(_Reloj-ciclo*20.0-2.8-3.3*azar)/4.7;
            if (fase<=0 || fase>=1) return r;
            float sorteo=frac(ciclo*.1031+.58973);
            sorteo*=sorteo+33.33;
            float tipo=floor(frac(sorteo*(sorteo*2.0))*3.0);
            // Una única posición/variante por ciclo, con deriva corta dentro de la bruma.
            float3 centroL=_CentroRostro.xyz+float3(lerp(-.48,.52,fase),
                (frac(azar*9.1)-.5)*.56,(frac(azar*7.1)-.5)*_CentroRostro.w*.085);
            float3 posL=mul(_MundoAAncla,float4(ro,1)).xyz;
            // Cámara-facing, pero su brillo solo se añade en la densidad del volumen.
            // Resolver el plano desde su centro local evitando invertir una matriz por píxel.
            float3 rightL=mul((float3x3)_MundoAAncla,camRight);
            float3 upL=mul((float3x3)_MundoAAncla,camUp);
            float3 normalPlano=cross(rightL,upL);
            float den=dot(dL,normalPlano);
            if(abs(den)<1e-6) return r;
            float dist=dot(centroL-posL,normalPlano)/den;
            if(dist<t0 || dist>t1) return r;
            // Cramer local: preserva proporción aparente aun con escala no uniforme del mapa.
            float3 rel=posL+dL*dist-centroL;
            float3 detR=cross(upL,normalPlano);
            float det=dot(rightL,detR);
            if(abs(det)<1e-7) return r;
            float2 q=float2(dot(rel,detR),dot(rel,cross(normalPlano,rightL)))/det;
            float giro=(frac(azar*5.73+.13)-.5)*.838;
            float ss=sin(giro),cc=cos(giro);
            float radio=lerp(5.9,7.30,frac(azar*11.37+.31));
            float2 uv=float2(q.x*cc-q.y*ss,q.x*ss+q.y*cc)/radio+.5;
            if(any(uv<0)||any(uv>1)) return r;
            float mask=tipo<.5?tex2Dlod(_Aparicion,float4(uv,0,0)).r:
                tipo<1.5?tex2Dlod(_AparicionFrontal,float4(uv,0,0)).r:tex2Dlod(_AparicionPerfil,float4(1.0-uv.x,uv.y,0,0)).r;
            r.t=dist;
            // Sin silueta rectangular: desvanecer textura y ocluir detrás del terreno.
            float marco=smoothstep(.0,.15,min(min(uv.x,1-uv.x),min(uv.y,1-uv.y)));
            r.mascara=smoothstep(.012,.42,mask)*marco*smoothstep(.02,.31,fase)
                *(1.0-smoothstep(.58,.96,fase))*smoothstep(.0,.85,t1-dist);
            return r;
        }

        float4 Marchar(v2f i) : SV_Target
        {
            float3 fw=-UNITY_MATRIX_V[2].xyz;
            float3 up=UNITY_MATRIX_V[1].xyz;
            float3 rig=UNITY_MATRIX_V[0].xyz;
            float3 ro=_WorldSpaceCameraPos;
            float3 rd;
            if(unity_OrthoParams.w>.5)
            {
                ro=i.world-fw*dot(i.world-_WorldSpaceCameraPos,fw);
                rd=fw;
            }
            else rd=normalize(i.world-ro);
            float3 ol=mul(_MundoAAncla,float4(ro,1)).xyz;
            float3 dl=mul((float3x3)_MundoAAncla,rd);
            float3 inv=(step(0.0,dl)*2.0-1.0)/max(abs(dl),1e-6);
            float3 a=(_CajaMin.xyz-ol)*inv;
            float3 b=(_CajaMax.xyz-ol)*inv;
            float3 mn=min(a,b), mx=max(a,b);
            float eje=max(.001,dot(rd,fw));
            float t0=max(_ProjectionParams.y/eje,max(mn.x,max(mn.y,mn.z)));
            float raw=SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture,UNITY_PROJ_COORD(i.screen));
            float limite=max(0.0,(EyeDepth(raw)-.035)/eje);
            float finCaja=min(mx.x,min(mx.y,mx.z));
            float t1=min(limite,finCaja);
            if(t1<=t0) return 0;
            int pasos=clamp(_Pasos,12,40);
            // La profundidad de un objeto limita el ultimo tramo, no redistribuye
            // toda la nube. Sin fase por pixel: protege la silueta al mover camara.
            float anchoRayo=finCaja-t0;
            // Fase coherente en espacio del mundo, no un patrón de pantalla.
            // Desacopla las láminas paralelas sin parpadeo al mover la cámara.
            float tAncla=abs(dl.x)>.015 ? clamp((_AnclaLocal.x-ol.x)/dl.x,t0,finCaja) : (t0+finCaja)*.5;
            float3 inicioMundo=ro+rd*tAncla;
            float faseMarcha=.50+sin(dot(inicioMundo,float3(.89,.51,1.28)))*.24
                              +sin(dot(inicioMundo,float3(.47,1.02,-.73)))*.13;
            float3 rango=max(.01,_CajaMax.xyz-_CajaMin.xyz);
            float3 flujo=_DireccionFlujo.xyz;
            float3 transversal=float3(flujo.z,0,-flujo.x);
            float3 offsetMedio=float3(.319,.173,.731);
            float3 offsetFino=float3(.741,.386,.227);
            float3 color=0;
            float tr=1.0;
            Rostro rostro=PrepararRostro(ro,rd,ol,dl,t0,t1,up,rig,fw);
            [loop] for(int k=0;k<40;k++)
            {
                if(k>=pasos || tr<.025) break;
                // Mas resolución cerca de la proa; el calendario de muestras no
                // depende de dónde interrumpa una ladera o un objeto opaco.
                float a0=(float)k/pasos, a1=(float)(k+1)/pasos;
                float desde=t0+anchoRayo*a0*(.60+.40*a0);
                if(desde>=t1) break;
                float tramo=min(t1,t0+anchoRayo*a1*(.60+.40*a1))-desde;
                float t=desde+tramo*faseMarcha;
                float3 l=ol+dl*t;
                float3 q=(l-_CajaMin.xyz)/rango;
                float3 w=ro+rd*t;

                // Conservar el perfil alto previo aunque la base del volumen baje.
                float h=(l.y-_PerfilVertical.x)/max(.01,_PerfilVertical.y);
                float sAlt=saturate(h);
                float3 dominio=(w-flujo*_Reloj*lerp(.28,.12,sAlt))*float3(.035,.031,.034);
                float4 macro=tex3Dlod(_Campo,float4(dominio+float3(.17,.36,.09),0));
                float3 remolino=float3(macro.g-macro.a,macro.b-macro.r,macro.a-macro.b);
                float3 p=dominio+remolino*float3(.24,.28,.22);
                float4 n=tex3Dlod(_Campo,float4(p+float3(.61,.04,.23),0));
                // Campo oblicuo y deriva ascendente independientes: no generar vetas horizontales.
                float3 oblicuo=float3(w.x*.018+w.y*.035,w.y*.026+w.z*.026,w.z*.035-w.x*.017);
                float4 f=tex3Dlod(_Campo,float4(oblicuo+remolino*.14+offsetMedio-
                    float3(_Reloj*.006,_Reloj*.013,-_Reloj*.004),0));
                float4 grano=tex3Dlod(_Campo,float4(p*2.57+offsetFino+f.rgb*.15-
                    float3(_Reloj*.008,-_Reloj*.009,_Reloj*.004),0));

                float borde=(l.x-_AnclaLocal.x)/max(1.0,_AnclaLocal.w);
                float desgarro=(macro.r-.5)*.26+(n.g-.5)*.19+(f.g-.5)*.105;
                float flancos=smoothstep(.001,.22,min(q.z,1-q.z))*
                    smoothstep(-.04,.18,min(q.z,1-q.z)+(f.g-.5)*.15);
                float fondo=1-smoothstep(.82,1.0,q.x);
                float frente=smoothstep(-.12,.185,borde+desgarro-sAlt*.16)*smoothstep(-.028,.157,borde);
                float altg=(macro.r-.5)*.46+(n.g-.5)*.28+(f.r-.5)*.11;
                float altura=h-altg+.19*(1-smoothstep(.03,.51,borde));
                float techo=1-smoothstep(.30,.91,altura);
                float cuerpo=smoothstep(-.045,.10,h)*techo*frente*
                    smoothstep(.25,.68,macro.r*.31+n.r*.35+n.g*.21+f.a*.13);

                // Lenguas anchas cerca del suelo, con núcleos discontinuos para que no formen una cinta.
                float planta=smoothstep(0,.105,q.y)*(1-smoothstep(.145,.40,h));
                float rompe=smoothstep(.29,.73,n.g*.33+macro.b*.34+f.r*.27+grano.r*.06);
                float avanceRasante=smoothstep(-.17,.16,borde+desgarro)*smoothstep(-.092,.13,borde);
                float pies=planta*rompe*avanceRasante*lerp(.68,1.05,1-sAlt);
                float dens=flancos*fondo*(cuerpo+pies);
                // Final suave junto a geometría, sin desplazar muestras de la silueta ni
                // rellenar más allá del buffer de profundidad opaco.
                float encuentro=smoothstep(.0,lerp(1.65,.72,sAlt),limite-t);
                dens*=encuentro;
                float opacity=1-exp(-dens*tramo*.69);
                float realce=smoothstep(.24,.68,n.r*.55+f.r*.45)-smoothstep(.10,.88,macro.r);
                float curvaLuz=(n.g-macro.b)*.41+(f.r-.5)*.31+(grano.g-.5)*.081+realce*.20;
                float ex=saturate(.18+curvaLuz+sAlt*.24+rompe*.10);
                ex*=lerp(.66,1.1,_LuzDia);
                float3 luz=lerp(float3(.004,.008,.009),_Tinte.rgb,ex);
                luz*=lerp(.73,1.34,sAlt);
                if (rostro.t>=desde && rostro.t<desde+tramo)
                {
                    float enNube=smoothstep(-.056,.065,borde)*techo*flancos;
                    float espectro=rostro.mascara*enNube*lerp(.93,1.0,smoothstep(.014,.14,dens));
                    float3 palidez=lerp(_Tinte.rgb*.73,float3(.41,.53,.45),.87);
                    luz=lerp(luz,palidez,saturate(espectro*1.45));
                    opacity=max(opacity,espectro*.86);
                }
                luz=lerp(unity_FogColor.rgb,luz,Atmosfera(t*eje));
                color+=luz*opacity*tr;
                tr*=1.0-opacity;
            }
            return float4(color,1.0-tr);
        }
        ENDCG

        Pass
        {
            Name "VOLUMEN"
            ColorMask RGB
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment Marchar
            ENDCG
        }
        Pass
        {
            Name "COBERTURANIEBLA"
            Tags { "LightMode"="CoberturaNiebla" }
            ColorMask RGBA
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment Marchar
            ENDCG
        }
    }
    Fallback Off
}