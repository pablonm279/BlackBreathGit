Shader "GDD/Campania/PasoVientoHeladoClimaParticulas"
{
    Properties
    {
        _Color ("Color", Color) = (0.8,0.9,1,0.4)
        _Tinte ("Tinte horario", Color) = (1,1,1,1)
        _Luz ("Luz", Float) = 1
        _Modo ("0 copo, 1 lluvia, 2 impacto, 3 niebla, 4 cristal", Float) = 0
        _RuidoTex ("Ruido", 2D) = "gray" {}
        _SuavidadProfundidad ("Contacto suave", Float) = 1
        _Flipbook ("Jirones 8x8 (humo o nube)", 2D) = "black" {}
        _UsarFlipbook ("Usar jirones", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _RuidoTex, _Flipbook;
            float _UsarFlipbook;
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            fixed4 _Color, _Tinte;
            float _Luz, _Modo, _SuavidadProfundidad;
            // uv.z solo llega a los sistemas con jirones: azar fijo de cada particula.
            struct appdata { float4 vertex:POSITION; float4 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; float4 pantalla:TEXCOORD1; float3 world:TEXCOORD2; float azar:TEXCOORD3; };
            v2f vert(appdata v)
            {
                v2f o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.uv.xy; o.azar=v.uv.z; o.color=v.color;
                o.pantalla=ComputeScreenPos(o.pos); COMPUTE_EYEDEPTH(o.pantalla.z);
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz; return o;
            }
            // Hoja de 8x8 cuadros; el primero esta arriba a la izquierda.
            half4 Cuadro(float indice, float2 uv)
            {
                float n=fmod(indice,64), fila=floor(n/8), columna=n-fila*8;
                return tex2D(_Flipbook,float2((columna+uv.x)/8,1-(fila+1-uv.y)/8));
            }
            fixed4 frag(v2f i):SV_Target
            {
                float2 q=i.uv*2-1;
                float r=length(q);
                float alpha=1-smoothstep(.08,1,r);
                if (_Modo>.5 && _Modo<1.5)
                    alpha=(1-smoothstep(.03,.29,abs(q.x)))*(1-smoothstep(.35,1,abs(q.y)))*(.78-.36*q.y);
                else if (_Modo>1.5 && _Modo<2.5)
                    alpha=(1-smoothstep(.07,.23,abs(r-.55)))*(1-smoothstep(.8,1,r));
                else if (_Modo>2.5 && _Modo<3.5)
                {
                    float n=tex2D(_RuidoTex,i.uv*.060+i.world.xz*.006+float2(_Time.y*.001,0)).r;
                    float detalle=tex2D(_RuidoTex,i.uv*.16+float2(17,-_Time.y*.0007)).r;
                    alpha=pow(saturate(1-r*r),2)*smoothstep(.16,.74,n*.68+detalle*.32);
                }
                else if (_Modo>3.5)
                {
                    float cruz=exp2(-abs(q.x)*22)*exp2(-abs(q.y)*4)
                        +exp2(-abs(q.y)*22)*exp2(-abs(q.x)*4);
                    alpha=saturate(cruz*.65)*(1-smoothstep(.7,1,r));
                }
                half brillo=1;
                if (_UsarFlipbook>.5)
                {
                    // Jirones pintados: cada particula arranca en un cuadro propio, la mitad espejadas.
                    float2 uv=i.uv; if (i.azar>.5) uv.x=1-uv.x;
                    uv=clamp(.5+(uv-.5)*.86,.01,.99);
                    float n=i.azar*127+_Time.y*5;
                    half4 muestra=lerp(Cuadro(floor(n),uv),Cuadro(floor(n)+1,uv),frac(n));
                    half3 pintado=muestra.rgb;
                    #ifndef UNITY_COLORSPACE_GAMMA
                    pintado=LinearToGammaSpace(pintado);
                    #endif
                    brillo=lerp(.80,1.22,saturate(dot(pintado,half3(.33,.34,.33))*1.35));
                    alpha=saturate(muestra.a*1.5)*(1-smoothstep(.62,1,r));
                    // La nieve en suspensión se rompe en hebras al atravesar una ráfaga.
                    half hebra=.5+.5*sin(i.world.y*9+i.world.z*2+i.world.x*.64+_Time.y*1.3);
                    alpha*=lerp(.76,1.14,hebra);
                }
                float escena=LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture,UNITY_PROJ_COORD(i.pantalla)));
                float contacto=saturate((escena-i.pantalla.z)/max(.01,_SuavidadProfundidad));
                return fixed4(_Color.rgb*_Tinte.rgb*i.color.rgb*_Luz*brillo,_Color.a*i.color.a*alpha*contacto);
            }
            ENDCG
        }
    }
    Fallback Off
}
