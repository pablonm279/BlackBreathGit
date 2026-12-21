Shader "BlackBreath/Subterraneo"
{
    Properties
    {
        _MainTex ("Galeria", 2D) = "white" {}
        _Color ("Tinte", Color) = (1,1,1,1)
        _Orilla ("Base de la pared", Float) = .60
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST, _Color;
            float _Orilla;

            v2f_img vert(appdata_img v)
            {
                v2f_img o = vert_img(v);
                o.uv = TRANSFORM_TEX(v.texcoord, _MainTex);
                return o;
            }

            half4 frag(v2f_img i) : SV_Target
            {
                float2 p = i.uv;
                // Recuperar el techo que recorta la camara sin elevar el suelo.
                p.y += .15 * max(0, p.y - _Orilla);
                float y = p.y - _Orilla;

                // Romper la linea recta de la orilla sin desplazar las casillas.
                float x = p.x * 51;
                float borde = .0025*sin(x) + .0016*sin(3.7*x) + .0007*sin(9*x);
                p.y += borde * (1-smoothstep(.0,.036,abs(y)));

                half3 c = tex2D(_MainTex, p).rgb;

                // Sombra de contacto y primer plano en penumbra.
                float sombra = 1 - .29*exp2(-abs(y)*62);
                float suelo = lerp(.34,.67,smoothstep(.03,.47,p.y));
                float roca = lerp(.63,.86,smoothstep(.045,.48,max(c.r,c.b)));
                c *= sombra * lerp(suelo,roca,smoothstep(-.025,.04,y));
                return half4(c*_Color.rgb,1);
            }
            ENDCG
        }
    }
}
