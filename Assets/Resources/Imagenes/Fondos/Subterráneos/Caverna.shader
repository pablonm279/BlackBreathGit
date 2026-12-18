Shader "BlackBreath/Subterraneo"
{
    Properties
    {
        _MainTex ("Galeria", 2D) = "white" {}
        _Suelo ("Piso de piedra", 2D) = "gray" {}
        _Color ("Tinte", Color) = (1,1,1,1)

        _Orilla ("Inicio del camino", Float) = .41
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Lambert
        #pragma target 3.0
        sampler2D _MainTex, _Suelo;
        half4 _Color;

        float _Orilla;
        struct Input { float2 uv_MainTex; float2 uv_Suelo; };
        void surf(Input i, inout SurfaceOutput o)
        {
            float2 uv=i.uv_MainTex;
            float2 p=i.uv_Suelo;
            float x=(p.x-.52)*2.3;
            float y=uv.y-_Orilla;
            // Conservar el pie irregular de las paredes fuera del area de combate.
            float borde=.012*sin(17*x)+.006*sin(31*x)+.004*sin(73*x)-.074*x*x;
            float pared=smoothstep(-.034,.042,y-borde)*smoothstep(-.075,-.028,y);
            float2 piso=float2(.5+x*(.39+.23*p.y),p.y*1.55);
            half veta=tex2D(_Suelo,piso).g;
            half3 luz=tex2D(_MainTex,float2(.52+.105*x,_Orilla+.02*p.y),float2(.03,0),float2(0,.024)).rgb;
            half3 piedra=lerp(tex2D(_MainTex,float2(.52,_Orilla),float2(.05,0),float2(0,.04)).rgb,luz,.36);
            piedra*= (.21+veta*8)*(.46+.72*p.y)*(1-.63*saturate(x*x));
            // Relieve bajo del propio camino, sin las siluetas laterales.
            float2 centro=float2(.52+.14*x,.21+.43*p.y);
            half grano=tex2D(_MainTex,centro).g;
            half media=tex2D(_MainTex,centro,float2(.025,0),float2(0,.024)).g;
            piedra*=lerp(1,clamp((grano+.004)/(media+.004),.58,1.55),.35);
            o.Albedo=lerp(piedra,tex2D(_MainTex,uv).rgb,pared)*_Color.rgb;

            o.Alpha=1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
