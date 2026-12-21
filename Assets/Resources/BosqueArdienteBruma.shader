Shader "Campania/Bosque Ardiente/Bruma"
{
    Properties
    {
        _Reloj ("Tiempo", Float) = 0
        _Dia ("Luz diurna", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent-5" "RenderType"="Transparent" "IgnoreProjector"="True" }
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
            float _Dia, _Reloj, _SolBosque;
            float4 _ClimaBosque;
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            struct Entrada { float4 pos:POSITION; float4 uv:TEXCOORD0; };
            struct Salida { float4 pos:SV_POSITION; float4 uv:TEXCOORD0; float4 pantalla:TEXCOORD1; };
            Salida vert(Entrada v)
            {
                Salida o;
                if ((v.uv.w==3 && (_ClimaBosque.x+_ClimaBosque.y)<.005) ||
                    (v.uv.w==5 && _ClimaBosque.z<.005) ||
                    (v.uv.w==6 && _SolBosque*_Dia<.005) ||
                    (v.uv.w==4 && (_SolBosque+_ClimaBosque.x)*_Dia<.005)) v.pos.xyz=0;
                o.pos=UnityObjectToClipPos(v.pos);
                o.uv=v.uv;
                o.pantalla=ComputeScreenPos(o.pos);
                o.pantalla.z=-UnityObjectToViewPos(v.pos).z;
                return o;
            }
            float semilla(float2 p)
            {
                float3 a=frac(p.xyx*.1031);
                a+=dot(a,a.yzx+33.33);
                return frac((a.x+a.y)*a.z);
            }
            float ruido(float2 p)
            {
                float2 k=floor(p), f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(semilla(k),semilla(k+float2(1,0)),f.x),
                    lerp(semilla(k+float2(0,1)),semilla(k+1),f.x),f.y);
            }
            half4 frag(Salida i):SV_Target
            {
                float2 p=i.uv.xy*2-1;
                float fase=i.uv.z*41.3;
                float t=_Reloj;
                float fondo=LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture, UNITY_PROJ_COORD(i.pantalla)));
                float contacto=smoothstep(0,.49,fondo-i.pantalla.z);
                float cuerpo=saturate(1-dot(p,p));
                if(i.uv.w>.5 && i.uv.w<1.5)
                {
                    float pulso=.91+.09*sin(fase+t*2.2)+.04*sin(t*4.7+fase*3);
                    float luz=cuerpo*cuerpo*(.066+.29*exp2(-11*dot(p,p)));
                    return half4(half3(1,.203,.028)*luz*pulso*lerp(.32,1,contacto)*lerp(1,.66,_Dia),0);
                }
                if(i.uv.w>5.5)
                {
                    // La luz se abre al tocar el prado. El aire se mueve, la base permanece fija.
                    float x = p.x*(1+.27*p.y) + .026*sin(fase+t*.24);
                    float halo = exp2(-8*x*x);
                    float haz = exp2(-47*x*x) + .51*exp2(-134*(x-.29)*(x-.29));
                    float motas = ruido(float2(x*14+fase+t*.15,p.y*.54-t*.07));
                    float velo = smoothstep(-1,-.58,p.y)*(1-smoothstep(.28,1,p.y));
                    float luz = (.32*halo+.68*haz)*(.61+.39*motas)*velo*contacto;
                    return half4(half3(1,.72,.37)*luz*_SolBosque*_Dia*.176,0);
                }
                if(i.uv.w>4.5)
                {
                    // Bancos solapados con poca variación de densidad.
                    float2 deriva=float2(t*.065,-t*.038);
                    float2 d=p*1.3+fase-deriva;
                    float n=ruido(d);
                    float cobertura=.68+.32*n;
                    float borde=smoothstep(0,1,cuerpo);
                    float alfa=borde*cobertura*_ClimaBosque.z*.027*smoothstep(0,1.05,fondo-i.pantalla.z);
                    half3 tinte=lerp(half3(.092,.139,.168),half3(.302,.375,.38),_Dia);
                    return half4(tinte*alfa,alfa);
                }
                if(i.uv.w>3.5)
                {
                    half sol=_Dia*(_SolBosque+.522*_ClimaBosque.x);
                    half franja=exp2(-6*p.x*p.x)*(.83+.17*sin(13*p.x+fase+t*.35));
                    return half4(half3(1,.64,.28)*cuerpo*franja*contacto*sol*.039,0);
                }
                bool banco=i.uv.w>2.5;
                bool columna=i.uv.w>1.5 && !banco;
                float2 q=p*float2(2.1,1.75)+fase-float2(t*.105,t*(columna?.28:.024));
                float n=ruido(q);
                float grano=ruido(q*2.4+n*1.9+fase);
                float fibra=ruido(q*float2(3.6,6.2)+n*2.1);
                float masa=smoothstep(.21,.81,n*.49+grano*.34+fibra*.17);
                float a=cuerpo*cuerpo*masa*(columna?.88:.279)*contacto;
                half3 frio=lerp(half3(.026,.045,.061),half3(.119,.19,.18),_Dia);
                if(banco)
                {
                    half4 clima=_ClimaBosque;
                    half peso=dot(clima,half4(.16,.278,0,0));
                    half3 tinte=lerp(frio,half3(.406,.108,.024),clima.x);
                    half borde=smoothstep(0,.68,cuerpo);
                    half opacidad=borde*cuerpo*masa*peso*contacto*(.73+.23*i.uv.z);
                    return half4(tinte*opacidad,opacidad);
                }
                half3 humo=half3(.012,.009,.012)+half3(.19,.049,.008)*saturate(-p.y*1.7);
                return half4((columna?humo:frio)*a,a);
            }
            ENDCG
        }
    }
}
