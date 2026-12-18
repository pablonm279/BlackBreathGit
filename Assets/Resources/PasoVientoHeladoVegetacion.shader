Shader "GDD/Campania/PasoVientoHeladoVegetacion"
{
    Properties
    {
        _MainTex ("Vegetacion", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        _Cutoff ("Recorte", Range(0,1)) = .5
        _Glossiness ("Brillo", Range(0,1)) = .04
        _RespuestaViento ("Flexibilidad", Float) = 1
        _UsarColorVertices ("Color de las matas", Float) = 0
        _BrumaDistancia ("Bruma y niebla ambiental", Range(0,1)) = 1
        _EscarchaPaso ("0 normal, 1 ramas, 2 pasto", Float) = 0
        _LaminaPaso ("Vestigios", Float) = 0
        _UsarPizarra ("Piedra con la pizarra del acantilado", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Standard alphatest:_Cutoff fullforwardshadows vertex:vert addshadow nofog finalcolor:AplicarNiebla
        #pragma multi_compile_fog
        #pragma target 3.0
        sampler2D _MainTex;
        fixed4 _Color;
        half _Glossiness;
        float _RespuestaViento;
        float _UsarColorVertices;
        half _BrumaDistancia;
        sampler2D _PasoPizarra;
        half _UsarPizarra, _LaminaPaso, _EscarchaPaso;
        float4 _PasoVientoGlobal;
        float _PasoBrumaInicio, _PasoBrumaFin, _PasoLuzDiurna;
        struct Input { float2 uv_MainTex; float4 color:COLOR; float3 worldPos; };
        void vert(inout appdata_full v)
        {
            float3 mundo=mul(unity_ObjectToWorld,v.vertex).xyz;
            float altura=length(mul((float3x3)unity_ObjectToWorld,float3(0,1,0)));
            float peso=saturate(v.texcoord.y); peso*=peso;
            if (_LaminaPaso>.5) peso=v.color.a;
            // Misma fase y pulso que VientoPasoVientoHelado.FuerzaEn, con propagacion espacial.
            float fase=_PasoVientoGlobal.w*.42-dot(mundo.xz,_PasoVientoGlobal.xy)*.09;
            float racha=_PasoVientoGlobal.z*(.20+.80*pow(.5+.5*sin(fase),3));
            float detalle=sin(_PasoVientoGlobal.w*1.8+mundo.x*.43+mundo.z*.21)*_PasoVientoGlobal.z*.006;
            mundo.xz+=_PasoVientoGlobal.xy*altura*peso*(racha*.035+detalle)*_RespuestaViento;
            if (_LaminaPaso>.5)
                mundo.y+=peso*altura*.029*_PasoVientoGlobal.z*sin(fase*5+mundo.x*4);
            v.vertex=mul(unity_WorldToObject,float4(mundo,1));
        }
        // Solo el interior de la lamina (arriba tiene nieve), reflejado para que no se vean cortes.
        half3 Pizarra(float2 uv)
        {
            uv=1-abs(frac(uv*float2(.30,.90)*.5)*2-1);
            return tex2D(_PasoPizarra,float2(.025,.10)+uv*float2(.95,.68)).rgb;
        }
        void surf(Input i, inout SurfaceOutputStandard o)
        {
            fixed4 color=tex2D(_MainTex,i.uv_MainTex)*_Color*lerp(fixed4(1,1,1,1),i.color,_UsarColorVertices);
            // Recupera el dibujo en los negros de las láminas sin agregar emisión ni perder la noche.
            float tono=dot(color.rgb,float3(.299,.587,.114));
            o.Albedo=lerp(color.rgb,fixed3(.18,.22,.26),.24*(1-saturate(tono*2)));
            if(_LaminaPaso>.5)
            {
                half rojo=saturate((color.r-color.g*1.36)*6);
                half3 pigmento=color.rgb*lerp(half3(1.32,1.27,1.22),half3(1.91,1.07,.97),rojo);
                o.Albedo=lerp(o.Albedo,pigmento,.94);
                // Luz difundida por la nieve, sin emisivos que atraviesen la niebla de guerra.
                o.Emission=min(.057,pigmento*.12)*_PasoLuzDiurna;
            }
            if(_EscarchaPaso>.5)
            {
                half nieve=smoothstep(.22,.69,tono);
                half matiz=.5+.5*sin(i.worldPos.x*1.77+i.worldPos.z*2.28);
                if(_EscarchaPaso>1.5)
                {
                    half3 pasto=lerp(half3(.25,.093,.028),half3(.56,.32,.092),matiz);
                    o.Albedo=lerp(color.rgb,pasto,.56);
                }
                else
                {
                    half3 corteza=color.rgb*half3(1.16,.91,.79)+half3(.022,.019,.018);
                    o.Albedo=lerp(corteza,color.rgb*half3(.90,.98,1.06),nieve);
                    o.Emission=half3(.06,.08,.10)*nieve*_PasoLuzDiurna;
                }
            }
            if(_UsarPizarra>.5)
            {
                float3 n=cross(ddy(i.worldPos),ddx(i.worldPos));
                n*=rsqrt(max(1e-9,dot(n,n)));
                float3 pesos=pow(abs(n),4); pesos/=max(.001,pesos.x+pesos.y+pesos.z);
                half3 foto=Pizarra(i.worldPos.zy)*pesos.x+Pizarra(i.worldPos.xz)*pesos.y+Pizarra(i.worldPos.xy)*pesos.z;
                half veta=clamp(dot(foto,half3(.24,.68,.08))/.075,.42,2.2);
                o.Albedo=lerp(o.Albedo*lerp(1,veta,.85),foto*1.5,.30);
            }
            float distancia=smoothstep(_PasoBrumaInicio-8,max(_PasoBrumaInicio+1,_PasoBrumaFin),i.worldPos.z);
            o.Albedo=lerp(o.Albedo,fixed3(.40,.48,.55),distancia*.40*_BrumaDistancia);
            o.Alpha=color.a;
            o.Metallic=0; o.Smoothness=min(_Glossiness,.08);
        }
        void AplicarNiebla(Input i, SurfaceOutputStandard o, inout fixed4 color)
        {
            #if defined(FOG_LINEAR) || defined(FOG_EXP) || defined(FOG_EXP2)
            UNITY_CALC_FOG_FACTOR(UnityWorldToClipPos(i.worldPos).z);
            #ifdef UNITY_PASS_FORWARDADD
                color.rgb=lerp(color.rgb,fixed3(0,0,0),(1-saturate(unityFogFactor))*_BrumaDistancia);
            #else
                color.rgb=lerp(color.rgb,unity_FogColor.rgb,(1-saturate(unityFogFactor))*_BrumaDistancia);
            #endif
            #endif
        }
        ENDCG
    }
    Fallback "Transparent/Cutout/Diffuse"
}
