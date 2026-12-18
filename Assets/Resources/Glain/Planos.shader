Shader "BlackBreath/PlanosGlain"
{
    Properties
    {
        _MainTex ("Claro", 2D) = "white" {}
        _Copa ("Ramas", 2D) = "black" {}
        _Troncos ("Lindero", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent-55" "RenderType"="Transparent" "DisableBatching"="True" }
        ZWrite Off Cull Off Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex, _Troncos, _Copa;
            float4 _MainTex_ST, _Tinte, _Vista, _Lugar;
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            V vert(appdata_base v)
            {
                V o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=TRANSFORM_TEX(v.texcoord,_MainTex);
                return o;
            }
            float hash(float2 p) { return frac(sin(dot(p,float2(41.3,77.9)))*43758.5); }
            float nube(float2 p)
            {
                float2 a=floor(p), f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(hash(a),hash(a+float2(1,0)),f.x),
                            lerp(hash(a+float2(0,1)),hash(a+1),f.x),f.y);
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
            half4 frag(V i):SV_Target
            {
                float2 uv=i.uv;
                // Recuperar las copas y el arco sobre el lindero elevado.
                float cielo = clamp(.94-(.60*_MainTex_ST.y+_MainTex_ST.w),0,.084);
                uv.y += cielo*saturate((uv.y-abs(_Bosque.w))/.29);
                if (uv.y<.51) return 0;
                float t=_Vista.w, lluvia=_Lugar.x;
                float2 centro=uv-float2(.5,.65);
                float2 ojo=_Vista.xy-centro*_Vista.z;
                float soplo=sin(t*.72)+.43*sin(t*1.51);
                float2 deriva=float2(.0028*soplo,.0009*sin(t*.58));
                // La tinta oscura de los robles y del santuario tapa el bosque lejano.
                half3 baseColor=tex2D(_MainTex,paisaje(uv)).rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                baseColor=LinearToGammaSpace(baseColor);
                #endif
                float luz=dot(baseColor,float3(.43,.42,.15));
                float hueco=smoothstep(.093,.23,luz)*smoothstep(.58,.69,uv.y);
                float2 fondo=uv-ojo*.48-deriva;
                float2 arbol=float2(fondo.x*2.78+_Lugar.y,(fondo.y-.63)*3.62);
                half4 bosque=tex2D(_Troncos,arbol);
                float mascara=bosque.a*hueco*.64*smoothstep(0,.2,arbol.y)*(1-smoothstep(.92,1,arbol.y));
                half3 humo=lerp(half3(.69,.39,.34),half3(.62,.68,.74),lluvia);
                half3 oscuro=lerp(half3(.19,.105,.14),half3(.18,.16,.21),lluvia);
                half3 madera=oscuro+bosque.rgb*.16;
                half3 luzBruma=humo;
                #ifndef UNITY_COLORSPACE_GAMMA
                madera=GammaToLinearSpace(madera);
                luzBruma=GammaToLinearSpace(humo);
                #endif
                half4 col=half4(madera*mascara,mascara);
                // Dos bancos de humo de velocidades distintas se separan al mover la camara.
                float2 br=uv+ojo*.32;
                float2 p=br*float2(5,22)-float2(t*.17,t*.08);
                float velo=nube(p)*.64+nube(p*2.3+float2(t*.19,1))*.36;
                float niebla=smoothstep(.23,.84,velo)*(1-smoothstep(.01,.145,abs(br.y-.66+.02*sin(br.x*17+t*.37))));
                niebla*=lerp(.19,.27,lluvia)*smoothstep(.51,.61,uv.y);
                col=lerp(col,half4(luzBruma,1),niebla);
                // Ramas cercanas con flexion creciente hacia las puntas.
                float2 cerca=uv+ojo*1.28;
                float x=lerp(cerca.x,1-cerca.x,_Lugar.z);
                float peso=saturate((1-abs(x-.5)*2)*1.8+(.96-uv.y)*2);
                float despeje = _Lugar.z*smoothstep(.42,.86,x);
                float2 rama=float2((x-.5)*.96+.5,1+(cerca.y-_Lugar.w)*1.82-despeje*.16);
                rama.x+=peso*.008*soplo;
                rama.y+=peso*(.011*sin(1.6*t+x*9)+.006*sin(2.4*t-13*x));
                half4 hoja=tex2D(_Copa,rama);
                hoja.a*=smoothstep(.53,.65,uv.y)*(1-smoothstep(.975,1,rama.y));
                col=lerp(col,half4(hoja.rgb*.72,1),hoja.a);
                col.rgb*=_Tinte.rgb;
                return col*_Tinte.a;
            }
            ENDCG
        }
    }
}


